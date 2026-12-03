using Microsoft.EntityFrameworkCore;
using PlantAlert.Api.Data;

namespace PlantAlert.Api.Services;

public class SimulatorService(IServiceScopeFactory scopeFactory, ILogger<SimulatorService> logger) : BackgroundService
{
    private const double BreachChance = 0.1;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await WriteReadings(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Simulator tick failed");
            }
        }
    }

    private async Task WriteReadings(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var machines = await db.Machines.AsNoTracking().Where(m => m.IsActive).ToListAsync(cancellationToken);
        db.Telemetry.AddRange(machines.Select(Reading));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Telemetry Reading(Machine machine)
    {
        (double Min, double Max)[] limits =
        [
            (machine.MinTemperature, machine.MaxTemperature),
            (machine.MinPressure, machine.MaxPressure),
            (machine.MinSpeed, machine.MaxSpeed)
        ];
        var values = limits.Select(l => Math.Round(l.Min + (l.Max - l.Min) * Random.Shared.NextDouble(), 1)).ToArray();

        var breach = Random.Shared.NextDouble() < BreachChance;
        if (breach)
        {
            var i = Random.Shared.Next(values.Length);
            var (min, max) = limits[i];
            var overshoot = (max - min) * (0.05 + 0.4 * Random.Shared.NextDouble());
            values[i] = Math.Round(Random.Shared.Next(2) == 0 ? max + overshoot : Math.Max(0, min - overshoot), 1);
        }

        return new Telemetry
        {
            MachineId = machine.Id,
            Timestamp = DateTimeOffset.UtcNow,
            Temperature = values[0],
            Pressure = values[1],
            Speed = values[2],
            Status = breach ? MachineStatus.Fault : MachineStatus.Running
        };
    }
}
