using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Commands.ApiKey;
using TornDiscordBot.Commands.Reminders;
using TornDiscordBot.Commands.Settings;
using TornDiscordBot.Data;
using TornDiscordBot.Interfaces.ApiKey;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Services.ApiKey;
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
            builder.Services.AddSingleton<IQuietHoursRepository, QuietHoursRepository>();
            builder.Services.AddTransient<IReminderService, ReminderService>();
            builder.Services.AddTransient<IKeyWarningService, KeyWarningService>();
            builder.Services.AddTransient<IKeyVerificationService, KeyVerificationService>();
            builder.Services.AddHostedService<ReminderBackgroundService>();
        }
    }

    extension(IHost host)
    {
        /// <summary>Adds the reminder and settings slash commands, with their forms and buttons.</summary>
        public void MapReminderModules()
        {
            host.AddApplicationCommandModule<ReminderCommands>();
            host.AddComponentInteractionModule<ModalInteractionContext, ReminderFormSubmissionModal>();
            host.AddComponentInteractionModule<ButtonInteractionContext, CheckKeyButtonHandler>();
            host.AddApplicationCommandModule<SettingsCommands>();
            host.AddComponentInteractionModule<ButtonInteractionContext, ChangeSnoozeButtonHandler>();
            host.AddComponentInteractionModule<ModalInteractionContext, SnoozeFormSubmissionModal>();
            host.AddComponentInteractionModule<ButtonInteractionContext, QuietHoursButtonHandler>();
            host.AddComponentInteractionModule<ModalInteractionContext, QuietHoursFormSubmissionModal>();
            host.AddComponentInteractionModule<ButtonInteractionContext, ChangeAddictionThresholdButtonHandler>();
            host.AddComponentInteractionModule<ModalInteractionContext, AddictionThresholdFormSubmissionModal>();
        }
    }
}
