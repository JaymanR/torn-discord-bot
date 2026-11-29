namespace TornDiscordBot.Entities;

/// <summary>A Discord user who has registered with the bot.</summary>
public class RegisteredUser
{
    public ulong DiscordUserId { get; set; }
    public required byte[] EncryptedTornApiKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Whether the user has been told that Torn rejects their key. Cleared once a key works again.</summary>
    public bool RejectedKeyWarningSent { get; set; }
}
