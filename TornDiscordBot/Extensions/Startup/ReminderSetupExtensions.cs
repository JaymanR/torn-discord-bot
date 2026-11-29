using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Commands;
using TornDiscordBot.Data;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Services.Reminders;

namespace TornDiscordBot.Extensions.Startup;

/// <summary>Setup for the reminder feature.</summary>
public static class ReminderSetupExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>Registers the reminder background service and what it depends on.</summary>
        public void AddReminderService()
        {
            builder.Services.TryAddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IReminderRepository, ReminderRepository>();
            builder.Services.AddTransient<IReminderService, ReminderService>();
            builder.Services.AddTransient<IKeyWarningService, KeyWarningService>();
            builder.Services.AddHostedService<ReminderBackgroundService>();
        }
    }

    extension(IHost host)
    {
        /// <summary>Adds the reminder slash command and menu handler.</summary>
        public void MapReminderModules()
        {
            host.AddApplicationCommandModule<ReminderCommands>();
            host.AddComponentInteractionModule<StringMenuInteractionContext, ReminderMenuSelectionHandler>();
        }
    }
}
