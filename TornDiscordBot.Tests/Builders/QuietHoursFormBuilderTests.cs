using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the forms for setting and clearing quiet hours.</summary>
public sealed class QuietHoursFormBuilderTests
{
    [Fact]
    public void SetForm_AsksForAtLeastOneDay_ListedFromMonday()
    {
        var days = GetCheckboxes(QuietHoursFormBuilder.CreateSetForm(QuietHours.Default));

        Assert.Equal(
            ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"],
            days.Options!.Select(option => option.Value));
        Assert.DoesNotContain(days.Options!, option => option.Default);
        Assert.Equal(1, days.MinValues);
    }

    [Theory]
    [InlineData(QuietHoursFormBuilder.FromId, "23")]
    [InlineData(QuietHoursFormBuilder.UntilId, "7")]
    public void SetForm_OffersEveryHour_WithASuggestionSelected(string menuId, string suggested)
    {
        var options = GetMenuOptions(QuietHoursFormBuilder.CreateSetForm(QuietHours.Default), menuId);

        Assert.Equal(Enumerable.Range(0, 24).Select(hour => hour.ToString()), options.Select(option => option.Value));
        Assert.Equal("00:00", options[0].Label);
        Assert.Equal(suggested, Assert.Single(options, option => option.Default).Value);
    }

    [Theory]
    [InlineData(QuietHours.TornTimeZoneId)]
    [InlineData("America/New_York")]
    public void SetForm_SelectsTheCurrentTimeZone(string timeZoneId)
    {
        var options = GetMenuOptions(
            QuietHoursFormBuilder.CreateSetForm(new QuietHours(timeZoneId, [])),
            QuietHoursFormBuilder.TimeZoneId);

        Assert.Equal(timeZoneId, Assert.Single(options, option => option.Default).Value);
    }

    [Fact]
    public void SetForm_OffersOnlyTimeZonesThatExist_AsManyAsADropdownHolds()
    {
        var options = GetMenuOptions(
            QuietHoursFormBuilder.CreateSetForm(QuietHours.Default), QuietHoursFormBuilder.TimeZoneId);

        Assert.InRange(options.Count, 1, 25);
        Assert.All(options, option => Assert.NotNull(TimeZoneInfo.FindSystemTimeZoneById(option.Value)));
    }

    [Fact]
    public void ClearForm_OffersTheDaysThatHaveHours_WithTheirHours()
    {
        var quietHours = QuietHours.Default
            .WithDays([DayOfWeek.Sunday], new TimeOnly(1, 0), new TimeOnly(9, 0))
            .WithDays([DayOfWeek.Monday], new TimeOnly(23, 0), new TimeOnly(7, 0));

        var days = GetCheckboxes(QuietHoursFormBuilder.CreateClearForm(quietHours));

        Assert.Equal(["Monday", "Sunday"], days.Options!.Select(option => option.Value));
        Assert.Equal(["23:00 – 07:00", "01:00 – 09:00"], days.Options!.Select(option => option.Description));
        Assert.Equal(2, days.MaxValues);
        Assert.Equal(1, days.MinValues);
    }

    private static CheckboxGroupProperties GetCheckboxes(ModalProperties form) =>
        Assert.Single(GetControls(form).OfType<CheckboxGroupProperties>());

    private static List<StringMenuSelectOptionProperties> GetMenuOptions(ModalProperties form, string menuId) =>
        Assert.Single(GetControls(form).OfType<StringMenuProperties>(), menu => menu.CustomId == menuId)
            .Options!.ToList();

    private static IEnumerable<ILabelComponentProperties> GetControls(ModalProperties form) =>
        form.Components!.Select(component => Assert.IsType<LabelProperties>(component).Component);
}
