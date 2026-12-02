using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using PlantAlert.Api.Data;
using PlantAlert.Api.Services;

namespace PlantAlert.Api.Tests;

public class AlertEvaluatorServiceTests
{
    private AppDbContext db = null!;
    private AlertEvaluatorService service = null!;
    private Mock<HttpMessageHandler> webhook = null!;

    [SetUp]
    public void SetUp()
    {
        db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        db.Database.EnsureCreated();

        webhook = new Mock<HttpMessageHandler>();
        webhook.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Notifications:WebhookUrl"] = "http://hook.test/alert" })
            .Build();
        var notifier = new AlertNotifier(new HttpClient(webhook.Object), configuration, Mock.Of<ILogger<AlertNotifier>>());

        var provider = new Mock<IServiceProvider>();
        provider.Setup(p => p.GetService(typeof(AppDbContext))).Returns(db);
        provider.Setup(p => p.GetService(typeof(AlertNotifier))).Returns(notifier);
        var scope = new Mock<IServiceScope>();
        scope.Setup(s => s.ServiceProvider).Returns(provider.Object);
        var scopeFactory = new Mock<IServiceScopeFactory>();
        scopeFactory.Setup(f => f.CreateScope()).Returns(scope.Object);

        service = new AlertEvaluatorService(scopeFactory.Object, configuration, Mock.Of<ILogger<AlertEvaluatorService>>());
    }

    [TearDown]
    public void TearDown()
    {
        service.Dispose();
        db.Dispose();
    }

    private void AddReading(double temperature = 25, double pressure = 5, double speed = 40)
    {
        db.Telemetry.Add(new Telemetry
        {
            MachineId = 1,
            Timestamp = DateTimeOffset.UtcNow,
            Temperature = temperature,
            Pressure = pressure,
            Speed = speed,
            Status = MachineStatus.Running
        });
        db.SaveChanges();
    }

    private Task Evaluate() => service.RaiseAlerts(CancellationToken.None);

    [Test]
    public async Task InRangeReading_RaisesNoAlert()
    {
        AddReading();

        await Evaluate();

        Assert.That(await db.Alerts.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task Breach_RaisesOpenAlertPerBreachedMetric()
    {
        AddReading(temperature: 50, pressure: 8.5);

        await Evaluate();

        var alerts = await db.Alerts.ToListAsync();
        Assert.That(
            alerts.Select(a => (a.MachineId, a.Metric, a.Severity, a.Status)),
            Is.EquivalentTo(new[]
            {
                (1, Metric.Temperature, AlertSeverity.Critical, AlertStatus.Open),
                (1, Metric.Pressure, AlertSeverity.Warning, AlertStatus.Open)
            }));
    }

    private void VerifyWebhookCalls(Times times) =>
        webhook.Protected().Verify("SendAsync", times, ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());

    [Test]
    public async Task CriticalAlert_NotifiesWebhookOnce()
    {
        AddReading(temperature: 50);

        await Evaluate();

        VerifyWebhookCalls(Times.Once());
    }

    [Test]
    public async Task WarningAlert_DoesNotNotifyWebhook()
    {
        AddReading(temperature: 36);

        await Evaluate();

        Assert.That(await db.Alerts.CountAsync(), Is.EqualTo(1));
        VerifyWebhookCalls(Times.Never());
    }

    [Test]
    public async Task RepeatedCriticalBreach_NotifiesWebhookOnlyForTheFirstAlert()
    {
        AddReading(temperature: 50);
        await Evaluate();
        AddReading(temperature: 52);

        await Evaluate();

        VerifyWebhookCalls(Times.Once());
    }

    [Test]
    public async Task RepeatedBreachInOneBatch_RaisesOneAlert()
    {
        AddReading(temperature: 50);
        AddReading(temperature: 51);

        await Evaluate();

        Assert.That(await db.Alerts.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task BreachWhileAlertIsOpen_RaisesNoSecondAlert()
    {
        AddReading(temperature: 50);
        await Evaluate();
        AddReading(temperature: 52);

        await Evaluate();

        Assert.That(await db.Alerts.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task BreachAfterAcknowledge_RaisesNewAlert()
    {
        AddReading(temperature: 50);
        await Evaluate();
        var first = await db.Alerts.SingleAsync();
        first.Status = AlertStatus.Acknowledged;
        await db.SaveChangesAsync();
        AddReading(temperature: 51);

        await Evaluate();

        var alerts = await db.Alerts.ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(alerts, Has.Count.EqualTo(2));
            Assert.That(alerts.Count(a => a.Status == AlertStatus.Open), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ProcessedReadings_AreNotEvaluatedAgain()
    {
        AddReading(temperature: 50);
        await Evaluate();
        var alert = await db.Alerts.SingleAsync();
        alert.Status = AlertStatus.Acknowledged;
        await db.SaveChangesAsync();

        await Evaluate();

        Assert.That(await db.Alerts.CountAsync(), Is.EqualTo(1));
    }
}
