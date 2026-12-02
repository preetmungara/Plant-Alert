using Microsoft.EntityFrameworkCore;
using PlantAlert.Api.Data;

namespace PlantAlert.Api.Services;

public class AlertEvaluatorService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<AlertEvaluatorService> logger) : BackgroundService
{
    private long lastProcessedId;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            lastProcessedId = await db.Telemetry.MaxAsync(t => (long?)t.Id, stoppingToken) ?? 0;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(configuration.GetValue("AlertEvaluator:IntervalSeconds", 10)));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RaiseAlerts(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Alert evaluation failed");
            }
        }
    }

    public async Task RaiseAlerts(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var readings = await db.Telemetry.AsNoTracking()
            .Where(t => t.Id > lastProcessedId)
            .OrderBy(t => t.Id)
            .ToListAsync(cancellationToken);
        if (readings.Count == 0) return;

        var machines = await db.Machines.AsNoTracking().ToDictionaryAsync(m => m.Id, cancellationToken);
        var open = (await db.Alerts
                .Where(a => a.Status == AlertStatus.Open)
                .Select(a => new { a.MachineId, a.Metric })
                .ToListAsync(cancellationToken))
            .Select(a => (a.MachineId, a.Metric))
            .ToHashSet();

        foreach (var reading in readings)
        {
            foreach (var breach in ThresholdEvaluator.Evaluate(machines[reading.MachineId], reading))
            {
                if (!open.Add((reading.MachineId, breach.Metric))) continue;

                db.Alerts.Add(new Alert
                {
                    MachineId = reading.MachineId,
                    Metric = breach.Metric,
                    Value = breach.Value,
                    Limit = breach.Limit,
                    Severity = breach.Severity,
                    Status = AlertStatus.Open,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                logger.LogInformation(
                    "Alert raised: machine {MachineId} {Metric} {Value} beyond limit {Limit} ({Severity})",
                    reading.MachineId, breach.Metric, breach.Value, breach.Limit, breach.Severity);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        lastProcessedId = readings[^1].Id;
    }
}
