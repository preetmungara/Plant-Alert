using PlantAlert.Api.Data;

namespace PlantAlert.Api.Services;

public class AlertNotifier(HttpClient http, IConfiguration configuration, ILogger<AlertNotifier> logger)
{
    public async Task NotifyAsync(Alert alert, string machineName, CancellationToken cancellationToken)
    {
        var url = configuration["Notifications:WebhookUrl"];
        if (string.IsNullOrWhiteSpace(url)) return;

        try
        {
            var text = $"CRITICAL alert on {machineName}: {alert.Metric} {alert.Value} is beyond limit {alert.Limit}";
            using var response = await http.PostAsJsonAsync(url, new { text }, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Webhook notification failed for alert {AlertId}", alert.Id);
        }
    }
}
