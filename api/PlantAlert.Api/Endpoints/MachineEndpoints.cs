using Microsoft.EntityFrameworkCore;
using PlantAlert.Api.Data;

namespace PlantAlert.Api.Endpoints;

public record MachineSummary(Machine Machine, Telemetry? Latest, int OpenAlerts);

public record TelemetryInput(int MachineId, double Temperature, double Pressure, double Speed, MachineStatus Status, DateTimeOffset? Timestamp);

public static class MachineEndpoints
{
    public static void MapMachineEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("").WithTags("Machines");
        group.MapGet("/api/machines", async (AppDbContext db) =>
            await Summarize(db, db.Machines.OrderBy(m => m.Name)).ToListAsync());

        group.MapGet("/api/machines/{id:int}", async (int id, AppDbContext db) =>
            await Summarize(db, db.Machines.Where(m => m.Id == id)).FirstOrDefaultAsync() is { } summary
                ? Results.Ok(summary)
                : Results.NotFound());

        group.MapGet("/api/machines/{id:int}/telemetry", async (int id, AppDbContext db, int take = 100) =>
        {
            if (!await db.Machines.AnyAsync(m => m.Id == id)) return Results.NotFound();
            var readings = await db.Telemetry.AsNoTracking()
                .Where(t => t.MachineId == id)
                .OrderByDescending(t => t.Timestamp)
                .Take(Math.Clamp(take, 1, 1000))
                .ToListAsync();
            return Results.Ok(readings);
        });

        group.MapPost("/api/telemetry", async (TelemetryInput input, AppDbContext db) =>
        {
            if (!double.IsFinite(input.Temperature) || !double.IsFinite(input.Pressure) || !double.IsFinite(input.Speed))
                return Results.BadRequest("Readings must be finite numbers.");
            if (!await db.Machines.AnyAsync(m => m.Id == input.MachineId))
                return Results.BadRequest($"Machine {input.MachineId} does not exist.");

            var reading = new Telemetry
            {
                MachineId = input.MachineId,
                Temperature = input.Temperature,
                Pressure = input.Pressure,
                Speed = input.Speed,
                Status = input.Status,
                Timestamp = input.Timestamp ?? DateTimeOffset.UtcNow
            };
            db.Telemetry.Add(reading);
            await db.SaveChangesAsync();
            return Results.Created($"/api/machines/{reading.MachineId}/telemetry", reading);
        });
    }

    private static IQueryable<MachineSummary> Summarize(AppDbContext db, IQueryable<Machine> machines) =>
        machines.AsNoTracking().Select(m => new MachineSummary(
            m,
            db.Telemetry.Where(t => t.MachineId == m.Id).OrderByDescending(t => t.Timestamp).FirstOrDefault(),
            db.Alerts.Count(a => a.MachineId == m.Id && a.Status == AlertStatus.Open)));
}
