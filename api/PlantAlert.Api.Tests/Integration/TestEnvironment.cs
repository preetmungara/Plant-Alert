using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.MsSql;

namespace PlantAlert.Api.Tests.Integration;

[SetUpFixture]
public class TestEnvironment
{
    public const string OperatorPassword = "Test-Operator-Pass-1";
    public const string SupervisorPassword = "Test-Supervisor-Pass-1";

    private static MsSqlContainer sql = null!;

    public static WebApplicationFactory<Program> Factory { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await sql.StartAsync();

        Environment.SetEnvironmentVariable(
            "ConnectionStrings__Sql",
            sql.GetConnectionString().Replace("Database=master", "Database=PlantAlertTests"));
        Environment.SetEnvironmentVariable("Auth__SigningKey", new string('k', 48));
        Environment.SetEnvironmentVariable("Auth__Users__operator__Password", OperatorPassword);
        Environment.SetEnvironmentVariable("Auth__Users__supervisor__Password", SupervisorPassword);
        Environment.SetEnvironmentVariable("Simulator__Enabled", "false");
        Environment.SetEnvironmentVariable("AlertEvaluator__IntervalSeconds", "1");

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        _ = Factory.Server;
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        await Factory.DisposeAsync();
        await sql.DisposeAsync();
    }
}
