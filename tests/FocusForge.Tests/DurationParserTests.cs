#nullable enable

using FocusForge.App.Services;

namespace FocusForge.Tests;

public class DurationParserTests
{
    [Theory]
    [InlineData("20 min", 1200)]
    [InlineData("1h 30m", 5400)]
    [InlineData("45 seconds", 45)]
    [InlineData("5:00", 300)]
    [InlineData("1:02:03", 3723)]
    public void Parse_KnownInputs_ReturnsExpectedSeconds(string input, int expectedSeconds)
    {
        var result = DurationParser.Parse(input);

        Assert.NotNull(result);
        Assert.Equal(expectedSeconds, (int)result.Value.TotalSeconds);
    }

    [Fact]
    public void Parse_InvalidInput_ReturnsNull()
    {
        Assert.Null(DurationParser.Parse("later-ish"));
    }
}
