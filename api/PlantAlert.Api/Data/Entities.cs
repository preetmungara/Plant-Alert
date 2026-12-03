namespace PlantAlert.Api.Data;

public enum MachineStatus { Running, Idle, Fault }

public enum Metric { Temperature, Pressure, Speed }

public enum AlertSeverity { Warning, Critical }

public enum AlertStatus { Open, Acknowledged }

public class Machine
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Type { get; set; }
    public double MinTemperature { get; set; }
    public double MaxTemperature { get; set; }
    public double MinPressure { get; set; }
    public double MaxPressure { get; set; }
    public double MinSpeed { get; set; }
    public double MaxSpeed { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Telemetry
{
    public long Id { get; set; }
    public int MachineId { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public double Temperature { get; set; }
    public double Pressure { get; set; }
    public double Speed { get; set; }
    public MachineStatus Status { get; set; }
}

public class Alert
{
    public int Id { get; set; }
    public int MachineId { get; set; }
    public Machine Machine { get; set; } = null!;
    public Metric Metric { get; set; }
    public double Value { get; set; }
    public double Limit { get; set; }
    public AlertSeverity Severity { get; set; }
    public AlertStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTimeOffset? AcknowledgedAt { get; set; }
}

public class MaintenanceRecord
{
    public int Id { get; set; }
    public int MachineId { get; set; }
    public Machine Machine { get; set; } = null!;
    public required string Description { get; set; }
    public required string PerformedBy { get; set; }
    public DateTimeOffset PerformedAt { get; set; }
}
