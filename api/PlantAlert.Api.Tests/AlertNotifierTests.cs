using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using PlantAlert.Api.Data;
using PlantAlert.Api.Services;

namespace PlantAlert.Api.Tests;

public class AlertNotifierTests
{
    private const string WebhookUrl = "http://hook.test/alert";

    private Mock<HttpMessageHandler> handler = null!;
    private Mock<ILogger<AlertNotifier>> logger = null!;
    private HttpClient http = null!;
    private string? sentBody;
    private Uri? sentUri;

    private static readonly Alert CriticalAlert = new()
    {
        Id = 7,
        MachineId = 1,
        Metric = Metric.Temperature,
        Value = 50,
        Limit = 35,
        Severity = AlertSeverity.Critical
    };

    [SetUp]
    public void SetUp()
    {
        sentBody = null;
        sentUri = null;
        handler = new Mock<HttpMessageHandler>();
        logger = new Mock<ILogger<AlertNotifier>>();
        http = new HttpClient(handler.Object);
    }

    [TearDown]
    public void TearDown() => http.Dispose();

    private void RespondWith(HttpStatusCode status) =>
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns(async (HttpRequestMessage request, CancellationToken _) =>
            {
                sentUri = request.RequestUri;
                sentBody = await request.Content!.ReadAsStringAsync();
                return new HttpResponseMessage(status);
            });

    private AlertNotifier Notifier(string? url) => new(
        http,
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Notifications:WebhookUrl"] = url }).Build(),
        logger.Object);

    private void VerifyErrorLogged(Times times) =>
        logger.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);

    [Test]
    public async Task ConfiguredUrl_PostsTextPayloadToWebhook()
    {
        RespondWith(HttpStatusCode.OK);

        await Notifier(WebhookUrl).NotifyAsync(CriticalAlert, "Machine 1", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(sentUri, Is.EqualTo(new Uri(WebhookUrl)));
            Assert.That(sentBody, Does.Contain("\"text\""));
            Assert.That(sentBody, Does.Contain("Machine 1").And.Contain("Temperature").And.Contain("50").And.Contain("35"));
        });
        VerifyErrorLogged(Times.Never());
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task NoUrl_SendsNothing(string? url)
    {
        RespondWith(HttpStatusCode.OK);

        await Notifier(url).NotifyAsync(CriticalAlert, "Machine 1", CancellationToken.None);

        handler.Protected().Verify(
            "SendAsync",
            Times.Never(),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Test]
    public async Task WebhookReturnsError_LogsErrorAndDoesNotThrow()
    {
        RespondWith(HttpStatusCode.InternalServerError);

        await Notifier(WebhookUrl).NotifyAsync(CriticalAlert, "Machine 1", CancellationToken.None);

        VerifyErrorLogged(Times.Once());
    }

    [Test]
    public async Task WebhookUnreachable_LogsErrorAndDoesNotThrow()
    {
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("connection refused"));

        await Notifier(WebhookUrl).NotifyAsync(CriticalAlert, "Machine 1", CancellationToken.None);

        VerifyErrorLogged(Times.Once());
    }
}
