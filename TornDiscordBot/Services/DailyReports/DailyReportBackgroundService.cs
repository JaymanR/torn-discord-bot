using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TornDiscordBot.Interfaces.DailyReports;

namespace TornDiscordBot.Services.DailyReports;

/// <summary>Runs the <see cref="IDailyReportService"/> in the background for as long as the bot is running.</summary>
public sealed class DailyReportBackgroundService(
    IServiceScopeFactory scopes,
    TimeProvider time,
    ILogger<DailyReportBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(1);

    /// <summary>Processes due reports at startup, then once a minute.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TickInterval, time);

        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IDailyReportService>().ProcessDueAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Checking daily reports failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
