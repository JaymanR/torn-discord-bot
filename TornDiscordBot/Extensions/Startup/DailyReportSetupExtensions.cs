using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Commands.DailyReports;
using TornDiscordBot.Commands.Settings;
using TornDiscordBot.Commands.Stats;
using TornDiscordBot.Data;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Services.DailyReports;

namespace TornDiscordBot.Extensions.Startup;

/// <summary>Setup for the daily report feature.</summary>
public static class DailyReportSetupExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        /// Registers the daily report background service and what it depends on. The reminder setup provides the
        /// quiet hours and key warnings it also uses.
        /// </summary>
        public void AddDailyReportService()
        {
            builder.Services.TryAddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IDailyReportRepository, DailyReportRepository>();
            builder.Services.AddTransient<IDailyReportService, DailyReportService>();
            builder.Services.AddHostedService<DailyReportBackgroundService>();
        }
    }

    extension(IHost host)
    {
        /// <summary>
        /// Adds the daily report and stats commands, the buttons and menu under their replies, and the settings panel
        /// buttons that turn the daily report on and off.
        /// </summary>
        public void MapDailyReportModules()
        {
            host.AddApplicationCommandModule<DailyReportCommands>();
            host.AddApplicationCommandModule<StatsCommands>();
            host.AddComponentInteractionModule<ButtonInteractionContext, StatsDetailButtonHandler>();
            host.AddComponentInteractionModule<StringMenuInteractionContext, StatsCompareMenuHandler>();
            host.AddComponentInteractionModule<ButtonInteractionContext, DailyReportButtonHandler>();
            host.AddComponentInteractionModule<ButtonInteractionContext, DailyReportViewButtonHandler>();
        }
    }
}
