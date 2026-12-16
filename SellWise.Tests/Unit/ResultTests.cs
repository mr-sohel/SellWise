using SellWise.Application.Common.Models;

namespace SellWise.Tests.Unit;

/// <summary>Pins the Result contract used by every command and query handler.</summary>
public class ResultTests {
    [Fact]
    public void Result_Success_HasNoErrors() {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Result_Failure_CarriesTheError() {
        var error = Error.Validation("Nope");
        var result = Result.Failure(error);

        Assert.True(result.IsFailure);
        Assert.Same(error, result.Errors[0]);
    }

    [Fact]
    public void ResultOfT_ValueThrowsOnFailure() {
        var result = Result<int>.Failure(Error.NotFound("missing"));

        Assert.True(result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
