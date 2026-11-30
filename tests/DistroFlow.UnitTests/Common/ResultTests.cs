using DistroFlow.Application.Common;

namespace DistroFlow.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void A_value_converts_to_a_successful_result()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void An_error_converts_to_a_failed_result()
    {
        Result<int> result = Error.NotFound("Employee not found.");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Result_without_a_value_can_succeed_or_fail()
    {
        Assert.True(Result.Success().IsSuccess);

        Result failed = Error.Conflict("Email in use.");
        Assert.False(failed.IsSuccess);
    }

    [Fact]
    public void Field_validation_error_keeps_the_field_and_messages()
    {
        var error = Error.Validation("Password", ["Too short.", "Needs a digit."]);

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(["Too short.", "Needs a digit."], error.FieldErrors!["Password"]);
    }
}
