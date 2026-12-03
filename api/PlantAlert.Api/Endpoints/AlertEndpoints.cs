using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PlantAlert.Api.Data;
using PlantAlert.Api.Services;

namespace PlantAlert.Api.Endpoints;

public record AlertView(
    int Id,
    int MachineId,
    string MachineName,
    Metric Metric,
    double Value,
    double Limit,
    AlertSeverity Severity,
    AlertStatus Status,
    DateTimeOffset CreatedAt,
    string? AcknowledgedBy,
    DateTimeOffset? AcknowledgedAt);

public static class AlertEndpoints
{
    public static void MapAlertEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("").WithTags("Alerts");
        group.MapGet("/api/alerts", async (AppDbContext db, AlertStatus? status, int? machineId) =>
            await Project(db.Alerts.AsNoTracking()
                    .Where(a => status == null || a.Status == status)
                    .Where(a => machineId == null || a.MachineId == machineId)
                    .OrderByDescending(a => a.CreatedAt))
                .ToListAsync());

        group.MapGet("/api/alerts/{id:int}", async (int id, AppDbContext db) =>
            await Project(db.Alerts.AsNoTracking().Where(a => a.Id == id)).FirstOrDefaultAsync() is { } alert
                ? Results.Ok(alert)
                : Results.NotFound());

        group.MapPost("/api/alerts/{id:int}/acknowledge", async (int id, AppDbContext db, ClaimsPrincipal user, ChangeFeed feed, ILogger<Program> logger) =>
        {
            var now = DateTimeOffset.UtcNow;
            var updated = await db.Alerts
                .Where(a => a.Id == id && a.Status == AlertStatus.Open)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Status, AlertStatus.Acknowledged)
                    .SetProperty(a => a.AcknowledgedBy, user.Identity!.Name)
                    .SetProperty(a => a.AcknowledgedAt, now));

            if (updated == 0)
                return await db.Alerts.AnyAsync(a => a.Id == id)
                    ? Results.Conflict("Alert is already acknowledged.")
                    : Results.NotFound();

            feed.Publish();
            logger.LogInformation("Alert {AlertId} acknowledged by {User}", id, user.Identity!.Name);
            return Results.Ok(await Project(db.Alerts.AsNoTracking().Where(a => a.Id == id)).FirstAsync());
        });
    }

    private static IQueryable<AlertView> Project(IQueryable<Alert> alerts) =>
        alerts.Select(a => new AlertView(
            a.Id, a.MachineId, a.Machine.Name, a.Metric, a.Value, a.Limit,
            a.Severity, a.Status, a.CreatedAt, a.AcknowledgedBy, a.AcknowledgedAt));
}
