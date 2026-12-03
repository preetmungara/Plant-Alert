using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PlantAlert.Api.Auth;
using PlantAlert.Api.Data;
using PlantAlert.Api.Services;

namespace PlantAlert.Api.Endpoints;

public record MachineInput(
    string? Name,
    string? Type,
    double MinTemperature,
    double MaxTemperature,
    double MinPressure,
    double MaxPressure,
    double MinSpeed,
    double MaxSpeed);

public record MachineSummary(Machine Machine, Telemetry? Latest, int OpenAlerts);

public record TelemetryInput(int MachineId, double Temperature, double Pressure, double Speed, MachineStatus Status, DateTimeOffset? Timestamp);

public static class MachineEndpoints
{
    public static void MapMachineEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("").WithTags("Machines");
        group.MapGet("/api/machines", async (AppDbContext db) =>
            await Summarize(db, db.Machines.Where(m => m.IsActive).OrderBy(m => m.Name)).ToListAsync());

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

        group.MapPost("/api/machines", (MachineInput input, AppDbContext db, ClaimsPrincipal user, ChangeFeed feed, ILogger<Program> logger) =>
            Save(new Machine { Name = "", Type = "" }, input, db, user, feed, logger))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Supervisor));

        group.MapPut("/api/machines/{id:int}", async (int id, MachineInput input, AppDbContext db, ClaimsPrincipal user, ChangeFeed feed, ILogger<Program> logger) =>
            await db.Machines.FirstOrDefaultAsync(m => m.Id == id && m.IsActive) is { } machine
                ? await Save(machine, input, db, user, feed, logger)
                : Results.NotFound())
            .RequireAuthorization(policy => policy.RequireRole(Roles.Supervisor));

        group.MapDelete("/api/machines/{id:int}", async (int id, AppDbContext db, ClaimsPrincipal user, ChangeFeed feed, ILogger<Program> logger) =>
        {
            var machine = await db.Machines.FirstOrDefaultAsync(m => m.Id == id && m.IsActive);
            if (machine is null) return Results.NotFound();
            machine.IsActive = false;
            await db.SaveChangesAsync();
            feed.Publish();
            logger.LogInformation("Machine {MachineId} retired by {User}", id, user.Identity!.Name);
            return Results.Ok(machine);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Supervisor));

        group.MapPost("/api/telemetry", async (TelemetryInput input, AppDbContext db) =>
        {
            if (!double.IsFinite(input.Temperature) || !double.IsFinite(input.Pressure) || !double.IsFinite(input.Speed))
                return Results.BadRequest("Readings must be finite numbers.");
            if (!await db.Machines.AnyAsync(m => m.Id == input.MachineId && m.IsActive))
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

    private static async Task<IResult> Save(Machine machine, MachineInput input, AppDbContext db, ClaimsPrincipal user, ChangeFeed feed, ILogger<Program> logger)
    {
        var limits = new[]
        {
            (input.MinTemperature, input.MaxTemperature),
            (input.MinPressure, input.MaxPressure),
            (input.MinSpeed, input.MaxSpeed)
        };
        var name = input.Name?.Trim();
        var type = input.Type?.Trim();
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(type) || name.Length > 50 || type.Length > 50)
            return Results.BadRequest("Name and type are required, 50 characters at most.");
        if (limits.Any(l => !double.IsFinite(l.Item1) || !double.IsFinite(l.Item2) || l.Item1 >= l.Item2))
            return Results.BadRequest("Each minimum must be below its maximum.");
        if (await db.Machines.AnyAsync(m => m.Name == name && m.Id != machine.Id))
            return Results.Conflict("A machine with this name already exists.");

        var isNew = machine.Id == 0;
        machine.Name = name;
        machine.Type = type;
        (machine.MinTemperature, machine.MaxTemperature) = limits[0];
        (machine.MinPressure, machine.MaxPressure) = limits[1];
        (machine.MinSpeed, machine.MaxSpeed) = limits[2];
        if (isNew) db.Machines.Add(machine);
        await db.SaveChangesAsync();
        feed.Publish();
        logger.LogInformation("Machine {MachineId} {Action} by {User}", machine.Id, isNew ? "created" : "updated", user.Identity!.Name);
        return isNew ? Results.Created($"/api/machines/{machine.Id}", machine) : Results.Ok(machine);
    }

    private static IQueryable<MachineSummary> Summarize(AppDbContext db, IQueryable<Machine> machines) =>
        machines.AsNoTracking().Select(m => new MachineSummary(
            m,
            db.Telemetry.Where(t => t.MachineId == m.Id).OrderByDescending(t => t.Timestamp).FirstOrDefault(),
            db.Alerts.Count(a => a.MachineId == m.Id && a.Status == AlertStatus.Open)));
}
