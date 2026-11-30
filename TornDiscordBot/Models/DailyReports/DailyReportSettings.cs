namespace TornDiscordBot.Models.DailyReports;

/// <summary>What a user has chosen about their daily report.</summary>
/// <param name="IsOn">Whether they get it.</param>
/// <param name="IsDetailed">Whether it has every stat that changed instead of a summary.</param>
public sealed record DailyReportSettings(bool IsOn, bool IsDetailed = false);
