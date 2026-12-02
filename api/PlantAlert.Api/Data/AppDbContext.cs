using Microsoft.EntityFrameworkCore;

namespace PlantAlert.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Machine> Machines => Set<Machine>();
    public DbSet<Telemetry> Telemetry => Set<Telemetry>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<string>().HaveMaxLength(200);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Machine>().HasIndex(m => m.Name).IsUnique();
        modelBuilder.Entity<Telemetry>().HasIndex(t => new { t.MachineId, t.Timestamp });
        modelBuilder.Entity<Telemetry>().HasOne<Machine>().WithMany().HasForeignKey(t => t.MachineId);
        modelBuilder.Entity<Alert>().HasIndex(a => new { a.MachineId, a.Metric, a.Status });
    }
}
