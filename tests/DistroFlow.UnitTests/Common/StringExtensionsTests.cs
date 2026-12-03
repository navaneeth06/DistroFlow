using DistroFlow.Application.Common;

namespace DistroFlow.UnitTests.Common;

public class StringExtensionsTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  +919876543210 ", "+919876543210")]
    public void NullIfBlank_trims_and_turns_blank_into_null(string? input, string? expected)
    {
        Assert.Equal(expected, input.NullIfBlank());
    }
}
