using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PlantAlert.Api.Auth;
using PlantAlert.Api.Data;
using PlantAlert.Api.Services;

namespace PlantAlert.Api.Endpoints;

public record MaintenanceView(int Id, int MachineId, string MachineName, string Description, string PerformedBy, DateTimeOffset PerformedAt);

public record MaintenanceInput(int MachineId, string? Description, DateTimeOffset? PerformedAt);

public static class MaintenanceEndpoints
{
    private const int MaxDescriptionLength = 200;

    public static void MapMaintenanceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("").WithTags("Maintenance");
        group.MapGet("/api/maintenance", async (AppDbContext db, int? machineId) =>
            await Project(db.MaintenanceRecords.AsNoTracking()
                    .Where(r => machineId == null || r.MachineId == machineId)
                    .OrderByDescending(r => r.PerformedAt))
                .ToListAsync());

        group.MapPost("/api/maintenance", async (MaintenanceInput input, AppDbContext db, ClaimsPrincipal user, ChangeFeed feed) =>
        {
            var description = input.Description?.Trim();
            if (string.IsNullOrEmpty(description) || description.Length > MaxDescriptionLength)
                return Results.BadRequest($"Description is required and must be at most {MaxDescriptionLength} characters.");
            if (!await db.Machines.AnyAsync(m => m.Id == input.MachineId && m.IsActive))
                return Results.BadRequest($"Machine {input.MachineId} does not exist.");

            var record = new MaintenanceRecord
            {
                MachineId = input.MachineId,
                Description = description,
                PerformedBy = user.Identity!.Name!,
                PerformedAt = input.PerformedAt ?? DateTimeOffset.UtcNow
            };
            db.MaintenanceRecords.Add(record);
            await db.SaveChangesAsync();
            feed.Publish();

            var view = await Project(db.MaintenanceRecords.AsNoTracking().Where(r => r.Id == record.Id)).FirstAsync();
            return Results.Created($"/api/maintenance?machineId={record.MachineId}", view);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Supervisor));
    }

    private static IQueryable<MaintenanceView> Project(IQueryable<MaintenanceRecord> records) =>
        records.Select(r => new MaintenanceView(r.Id, r.MachineId, r.Machine.Name, r.Description, r.PerformedBy, r.PerformedAt));
}
