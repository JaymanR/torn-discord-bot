using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.ApiKey;
using TornDiscordBot.Interfaces.Reminders;

namespace TornDiscordBot.Commands.Reminders;

/// <summary>Handles submissions of the reminder form opened by <c>/reminders</c>.</summary>
public class ReminderFormSubmissionModal(
    IRegisteredUserRepository users,
    IReminderRepository reminders,
    IKeyVerificationService keyVerification,
    IMessageSenderService messages) : ComponentInteractionModule<ModalInteractionContext>
{
    /// <summary>
    /// Turns on the ticked reminders, turns off the rest, and privately replies with what changed. Reminders that
    /// were just turned on are also confirmed by direct message, and the reply warns about anything that would stop
    /// a reminder arriving.
    /// </summary>
    [ComponentInteraction(ReminderFormBuilder.FormId)]
    public async Task SubmitAsync()
    {
        await RespondAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));

        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await ReplyAsync(ReminderFormBuilder.NotRegisteredReply);
            return;
        }

        var before = await reminders.GetEnabledTypesAsync(Context.User.Id);
        var after = GetTickedTypes();
        await reminders.SetEnabledTypesAsync(Context.User.Id, after);

        List<string> paragraphs = [ReminderFormBuilder.DescribeChanges(before, after)];
        var turnedOn = after.Except(before).ToList();

        if (turnedOn.Count > 0)
        {
            var confirmation = ReminderMessageBuilder.CreateConfirmation(turnedOn);

            if (!await messages.TrySendDirectMessageAsync(Context.User.Id, confirmation.Text))
                paragraphs.Add(ReminderFormBuilder.BlockedMessagesWarning);
        }

        if (await keyVerification.IsMissingBarsAccessAsync(Context.User.Id, after))
            paragraphs.Add(ReminderFormBuilder.MissingBarsAccessWarning);

        if (await keyVerification.IsMissingCompanyAccessAsync(Context.User.Id, after))
            paragraphs.Add(ReminderFormBuilder.MissingCompanyAccessWarning);

        await ReplyAsync(string.Join("\n\n", paragraphs));
    }

    /// <summary>Reads the ticked reminders from the submitted form.</summary>
    private List<ReminderType> GetTickedTypes() =>
    [
        .. Context.Components
            .OfType<Label>()
            .Select(label => label.Component)
            .OfType<CheckboxGroup>()
            .Single(checkboxes => checkboxes.CustomId == ReminderFormBuilder.CheckboxesId)
            .CheckedValues
            .Select(Enum.Parse<ReminderType>)
    ];

    /// <summary>Sends a reply that only the user can see.</summary>
    private Task<RestMessage> ReplyAsync(string content) =>
        FollowupAsync(new InteractionMessageProperties
        {
            Content = content,
            Flags = MessageFlags.Ephemeral | MessageFlags.SuppressEmbeds
        });
}
