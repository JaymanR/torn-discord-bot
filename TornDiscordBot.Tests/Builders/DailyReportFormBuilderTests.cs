using NetCord.Rest;
using TornDiscordBot.Builders;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the form for choosing how much the daily report says.</summary>
public sealed class DailyReportFormBuilderTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CreateForm_HasACheckboxShowingTheCurrentChoice(bool isDetailed)
    {
        var form = DailyReportFormBuilder.CreateForm(isDetailed);

        Assert.Equal(DailyReportFormBuilder.FormId, form.CustomId);
        var label = Assert.IsType<LabelProperties>(Assert.Single(form.Components!));
        var checkbox = Assert.IsType<CheckboxProperties>(label.Component);
        Assert.Equal(DailyReportFormBuilder.DetailedId, checkbox.CustomId);
        Assert.Equal(isDetailed, checkbox.Default);
    }
}
