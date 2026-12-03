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

        modelBuilder.Entity<Machine>().HasData(
            new Machine { Id = 1, Name = "Machine 1", Type = "Tablet Press", MinTemperature = 18, MaxTemperature = 35, MinPressure = 2, MaxPressure = 8, MinSpeed = 20, MaxSpeed = 60 },
            new Machine { Id = 2, Name = "Machine 2", Type = "Granulator", MinTemperature = 20, MaxTemperature = 45, MinPressure = 1, MaxPressure = 4, MinSpeed = 100, MaxSpeed = 400 },
            new Machine { Id = 3, Name = "Machine 3", Type = "Coating Pan", MinTemperature = 35, MaxTemperature = 60, MinPressure = 1, MaxPressure = 3, MinSpeed = 5, MaxSpeed = 20 },
            new Machine { Id = 4, Name = "Machine 4", Type = "Fluid Bed Dryer", MinTemperature = 40, MaxTemperature = 80, MinPressure = 1, MaxPressure = 2.5, MinSpeed = 900, MaxSpeed = 1500 },
            new Machine { Id = 5, Name = "Machine 5", Type = "Blister Packer", MinTemperature = 120, MaxTemperature = 160, MinPressure = 4, MaxPressure = 7, MinSpeed = 30, MaxSpeed = 120 });
    }
}
