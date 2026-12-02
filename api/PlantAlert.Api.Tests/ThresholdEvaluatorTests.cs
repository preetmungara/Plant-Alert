using PlantAlert.Api.Data;
using PlantAlert.Api.Services;

namespace PlantAlert.Api.Tests;

public class ThresholdEvaluatorTests
{
    private static Machine TestMachine() => new()
    {
        Id = 1,
        Name = "M-01",
        Type = "Test",
        MinTemperature = 10,
        MaxTemperature = 100,
        MinPressure = 1,
        MaxPressure = 10,
        MinSpeed = 100,
        MaxSpeed = 1000
    };

    private static Telemetry Reading(double temperature = 50, double pressure = 5, double speed = 500) => new()
    {
        MachineId = 1,
        Timestamp = DateTimeOffset.UtcNow,
        Temperature = temperature,
        Pressure = pressure,
        Speed = speed
    };

    [Test]
    public void InRange_ReturnsNoBreaches()
    {
        Assert.That(ThresholdEvaluator.Evaluate(TestMachine(), Reading()), Is.Empty);
    }

    [TestCase(10.0)]
    [TestCase(100.0)]
    public void ExactlyAtLimit_ReturnsNoBreaches(double temperature)
    {
        Assert.That(ThresholdEvaluator.Evaluate(TestMachine(), Reading(temperature: temperature)), Is.Empty);
    }

    [TestCase(105.0, AlertSeverity.Warning)]
    [TestCase(110.0, AlertSeverity.Warning)]
    [TestCase(110.5, AlertSeverity.Critical)]
    [TestCase(200.0, AlertSeverity.Critical)]
    public void AboveMaximum_ReportsMaximumAsLimit(double temperature, AlertSeverity expected)
    {
        var breach = ThresholdEvaluator.Evaluate(TestMachine(), Reading(temperature: temperature)).Single();

        Assert.Multiple(() =>
        {
            Assert.That(breach.Metric, Is.EqualTo(Metric.Temperature));
            Assert.That(breach.Value, Is.EqualTo(temperature));
            Assert.That(breach.Limit, Is.EqualTo(100));
            Assert.That(breach.Severity, Is.EqualTo(expected));
        });
    }

    [TestCase(9.5, AlertSeverity.Warning)]
    [TestCase(9.0, AlertSeverity.Warning)]
    [TestCase(8.0, AlertSeverity.Critical)]
    [TestCase(-5.0, AlertSeverity.Critical)]
    public void BelowMinimum_ReportsMinimumAsLimit(double temperature, AlertSeverity expected)
    {
        var breach = ThresholdEvaluator.Evaluate(TestMachine(), Reading(temperature: temperature)).Single();

        Assert.Multiple(() =>
        {
            Assert.That(breach.Limit, Is.EqualTo(10));
            Assert.That(breach.Severity, Is.EqualTo(expected));
        });
    }

    [Test]
    public void SeveralMetricsOutOfRange_ReportsEachOne()
    {
        var breaches = ThresholdEvaluator.Evaluate(TestMachine(), Reading(temperature: 150, pressure: 0.5, speed: 1050));

        Assert.Multiple(() =>
        {
            Assert.That(breaches, Has.Count.EqualTo(3));
            Assert.That(breaches.Single(b => b.Metric == Metric.Temperature).Severity, Is.EqualTo(AlertSeverity.Critical));
            Assert.That(breaches.Single(b => b.Metric == Metric.Pressure).Severity, Is.EqualTo(AlertSeverity.Critical));
            Assert.That(breaches.Single(b => b.Metric == Metric.Speed).Severity, Is.EqualTo(AlertSeverity.Warning));
        });
    }
}
