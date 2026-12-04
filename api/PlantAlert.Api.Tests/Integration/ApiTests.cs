using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PlantAlert.Api.Data;
using PlantAlert.Api.Endpoints;

namespace PlantAlert.Api.Tests.Integration;

public class ApiTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly TelemetryInput TemperatureBreach = new(1, 50, 5, 40, MachineStatus.Fault, null);

    [SetUp]
    public async Task ResetData()
    {
        using var scope = TestEnvironment.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Alerts.ExecuteDeleteAsync();
        await db.MaintenanceRecords.ExecuteDeleteAsync();
        await db.Telemetry.ExecuteDeleteAsync();
    }

    private static async Task<HttpClient> LoggedIn(string username, string password)
    {
        var client = TestEnvironment.Factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    private static Task<HttpClient> AsOperator() => LoggedIn("operator", TestEnvironment.OperatorPassword);

    private static Task<HttpClient> AsSupervisor() => LoggedIn("supervisor", TestEnvironment.SupervisorPassword);

    private static async Task<List<AlertView>> Alerts(HttpClient client, string status) =>
        (await client.GetFromJsonAsync<List<AlertView>>($"/api/alerts?status={status}", Json))!;

    private static async Task<T> Eventually<T>(Func<Task<T?>> probe) where T : class
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            if (await probe() is { } result) return result;
            await Task.Delay(250);
        }
        throw new TimeoutException("Condition was not met within 20 seconds.");
    }

    [Test]
    public async Task Health_WithoutToken_ReturnsHealthy()
    {
        using var client = TestEnvironment.Factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Multiple(async () =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo("Healthy"));
        });
    }

    [Test]
    public async Task Events_NeedsBearerToken_AndStreamsServerSentEvents()
    {
        using var client = await AsOperator();
        using var anonymous = TestEnvironment.Factory.CreateClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        using var denied = await anonymous.GetAsync("/api/events", HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        using var opened = await client.GetAsync("/api/events", HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        using var reader = new StreamReader(await opened.Content.ReadAsStreamAsync(timeout.Token));
        var firstLine = await reader.ReadLineAsync(timeout.Token);

        Assert.Multiple(() =>
        {
            Assert.That(firstLine, Is.EqualTo("event: changed"));
            Assert.That(denied.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(opened.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(opened.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/event-stream"));
        });
    }

    [Test]
    public async Task Login_WithValidCredentials_ReturnsTokenAndRole()
    {
        using var client = TestEnvironment.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("supervisor", TestEnvironment.SupervisorPassword));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(Json);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(login!.Token, Is.Not.Empty);
            Assert.That(login.Role, Is.EqualTo("Supervisor"));
        });
    }

    [Test]
    public async Task Login_WithWrongPassword_Returns401()
    {
        using var client = TestEnvironment.Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("operator", "wrong"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Login_WithBlankFields_Returns400()
    {
        using var client = TestEnvironment.Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("", ""));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Machines_WithoutToken_Returns401()
    {
        using var client = TestEnvironment.Factory.CreateClient();

        var response = await client.GetAsync("/api/machines");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Machines_AsOperator_ReturnsSeededMachines()
    {
        using var client = await AsOperator();

        var machines = await client.GetFromJsonAsync<List<MachineSummary>>("/api/machines", Json);

        Assert.That(machines!.Select(m => m.Machine.Name), Is.EquivalentTo(new[] { "Machine 1", "Machine 2", "Machine 3", "Machine 4", "Machine 5" }));
    }

    [Test]
    public async Task Telemetry_ForUnknownMachine_Returns400()
    {
        using var client = await AsOperator();

        var response = await client.PostAsJsonAsync("/api/telemetry", TemperatureBreach with { MachineId = 99 }, Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Breach_RaisesAlert_AcknowledgeWorksOnce_AndNextBreachRaisesNewAlert()
    {
        using var client = await AsOperator();

        var created = await client.PostAsJsonAsync("/api/telemetry", TemperatureBreach, Json);
        var alert = await Eventually(async () => (await Alerts(client, "Open")).SingleOrDefault());

        Assert.Multiple(() =>
        {
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(alert.MachineName, Is.EqualTo("Machine 1"));
            Assert.That(alert.Metric, Is.EqualTo(Metric.Temperature));
            Assert.That(alert.Limit, Is.EqualTo(35));
            Assert.That(alert.Severity, Is.EqualTo(AlertSeverity.Critical));
        });

        await client.PostAsJsonAsync("/api/telemetry", TemperatureBreach, Json);
        await Task.Delay(TimeSpan.FromSeconds(3));
        Assert.That(await Alerts(client, "Open"), Has.Count.EqualTo(1));

        var first = await client.PostAsync($"/api/alerts/{alert.Id}/acknowledge", null);
        var acknowledged = await first.Content.ReadFromJsonAsync<AlertView>(Json);
        var second = await client.PostAsync($"/api/alerts/{alert.Id}/acknowledge", null);

        Assert.Multiple(() =>
        {
            Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(acknowledged!.Status, Is.EqualTo(AlertStatus.Acknowledged));
            Assert.That(acknowledged.AcknowledgedBy, Is.EqualTo("operator"));
            Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        });

        await client.PostAsJsonAsync("/api/telemetry", TemperatureBreach, Json);
        var next = await Eventually(async () => (await Alerts(client, "Open")).SingleOrDefault());

        Assert.That(next.Id, Is.Not.EqualTo(alert.Id));
    }

    private static object MachineBody(string name, double minTemperature = 1, double maxTemperature = 2) => new
    {
        name,
        type = "Test",
        minTemperature,
        maxTemperature,
        minPressure = 1,
        maxPressure = 2,
        minSpeed = 1,
        maxSpeed = 2
    };

    [Test]
    public async Task Machine_CanBeCreatedUpdatedAndRetired_ByASupervisor()
    {
        using var supervisor = await AsSupervisor();

        var created = await supervisor.PostAsJsonAsync("/api/machines", MachineBody("Lifecycle"), Json);
        var machine = await created.Content.ReadFromJsonAsync<Machine>(Json);
        var updated = await supervisor.PutAsJsonAsync($"/api/machines/{machine!.Id}", MachineBody("Lifecycle 2", 5, 9), Json);
        var listed = await supervisor.GetFromJsonAsync<List<MachineSummary>>("/api/machines", Json);
        var retired = await supervisor.DeleteAsync($"/api/machines/{machine.Id}");
        var listedAfter = await supervisor.GetFromJsonAsync<List<MachineSummary>>("/api/machines", Json);
        var telemetry = await supervisor.PostAsJsonAsync("/api/telemetry", TemperatureBreach with { MachineId = machine.Id }, Json);
        var again = await supervisor.DeleteAsync($"/api/machines/{machine.Id}");

        Assert.Multiple(() =>
        {
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(updated.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(listed!.Single(s => s.Machine.Id == machine.Id).Machine, Has.Property("Name").EqualTo("Lifecycle 2").And.Property("MaxTemperature").EqualTo(9));
            Assert.That(retired.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(listedAfter!.Select(s => s.Machine.Id), Does.Not.Contain(machine.Id));
            Assert.That(telemetry.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(again.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        });
    }

    [Test]
    public async Task Machine_Changes_AreRejected_ForOperatorsAndBadInput()
    {
        using var operatorClient = await AsOperator();
        using var supervisor = await AsSupervisor();

        var forbidden = await operatorClient.PostAsJsonAsync("/api/machines", MachineBody("Nope"), Json);
        var badLimits = await supervisor.PostAsJsonAsync("/api/machines", MachineBody("Bad", 5, 5), Json);
        var noName = await supervisor.PostAsJsonAsync("/api/machines", MachineBody(" "), Json);
        var duplicate = await supervisor.PostAsJsonAsync("/api/machines", MachineBody("Machine 1"), Json);

        Assert.Multiple(() =>
        {
            Assert.That(forbidden.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(badLimits.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(noName.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        });
    }

    [Test]
    public async Task Alerts_CanBeFilteredByMachine()
    {
        using var client = await AsOperator();
        await client.PostAsJsonAsync("/api/telemetry", TemperatureBreach, Json);
        await Eventually(async () => (await Alerts(client, "Open")).SingleOrDefault());

        var forMachine1 = await client.GetFromJsonAsync<List<AlertView>>("/api/alerts?machineId=1", Json);
        var forMachine2 = await client.GetFromJsonAsync<List<AlertView>>("/api/alerts?machineId=2", Json);

        Assert.Multiple(() =>
        {
            Assert.That(forMachine1, Has.Count.EqualTo(1));
            Assert.That(forMachine2, Is.Empty);
        });
    }

    [Test]
    public async Task Acknowledge_UnknownAlert_Returns404()
    {
        using var client = await AsOperator();

        var response = await client.PostAsync("/api/alerts/999999/acknowledge", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Maintenance_AsOperator_Returns403()
    {
        using var client = await AsOperator();

        var response = await client.PostAsJsonAsync("/api/maintenance", new MaintenanceInput(1, "Replaced sensor", null), Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Maintenance_AsSupervisor_IsCreatedAndListed()
    {
        using var client = await AsSupervisor();

        var response = await client.PostAsJsonAsync("/api/maintenance", new MaintenanceInput(1, "Replaced sensor", null), Json);
        var created = await response.Content.ReadFromJsonAsync<MaintenanceView>(Json);
        var listed = await client.GetFromJsonAsync<List<MaintenanceView>>("/api/maintenance?machineId=1", Json);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(created!.PerformedBy, Is.EqualTo("supervisor"));
            Assert.That(listed!.Select(r => r.Id), Does.Contain(created.Id));
        });
    }

    [TestCase(1, "")]
    [TestCase(1, "   ")]
    [TestCase(99, "Replaced sensor")]
    public async Task Maintenance_WithInvalidInput_Returns400(int machineId, string description)
    {
        using var client = await AsSupervisor();

        var response = await client.PostAsJsonAsync("/api/maintenance", new MaintenanceInput(machineId, description, null), Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
