using PharmacyAttendance.Domain.Common;

namespace PharmacyAttendance.Domain.Tests;

public class ResultTests
{
    [Fact]
    public void Success_ShouldHaveNoError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_ShouldContainError()
    {
        var error = new Error("TEST_ERROR", "Something failed");
        var result = Result.Failure(error);

        Assert.True(result.IsFailure);
        Assert.Equal("TEST_ERROR", result.Error.Code);
    }
}
