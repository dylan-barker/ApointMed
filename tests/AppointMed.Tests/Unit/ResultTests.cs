using AppointMed.Api.Common.Results;
using Xunit;

namespace AppointMed.Tests.Unit;

public class ResultTests
{
    [Fact]
    public void Success_ExposesValue()
    {
        Result<string> result = "ok";

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal("ok", result.Value);
    }

    [Fact]
    public void Failure_ExposesErrorAndThrowsOnValue()
    {
        var error = Error.NotFound("not_found", "Not found.");
        Result<string> result = error;

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Failure_WithNullError_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => Result.Failure<string>(null!));
    }
}
