using PlantAlert.Api.Data;

namespace PlantAlert.Api.Services;

public record Breach(Metric Metric, double Value, double Limit, AlertSeverity Severity);

public static class ThresholdEvaluator
{
    private const double CriticalMargin = 0.1;

    public static List<Breach> Evaluate(Machine machine, Telemetry reading)
    {
        var breaches = new List<Breach>();
        Check(breaches, Metric.Temperature, reading.Temperature, machine.MinTemperature, machine.MaxTemperature);
        Check(breaches, Metric.Pressure, reading.Pressure, machine.MinPressure, machine.MaxPressure);
        Check(breaches, Metric.Speed, reading.Speed, machine.MinSpeed, machine.MaxSpeed);
        return breaches;
    }

    private static void Check(List<Breach> breaches, Metric metric, double value, double min, double max)
    {
        var limit = value > max ? max : value < min ? min : (double?)null;
        if (limit is not { } breached) return;

        var severity = Math.Abs(value - breached) > Math.Abs(breached) * CriticalMargin
            ? AlertSeverity.Critical
            : AlertSeverity.Warning;
        breaches.Add(new Breach(metric, value, breached, severity));
    }
}
