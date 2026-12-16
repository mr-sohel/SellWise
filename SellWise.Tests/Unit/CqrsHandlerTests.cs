using SellWise.Application.Common.Models;
using SellWise.Application.Features.Orders;
using SellWise.Application.Features.Orders.Commands;
using SellWise.Application.Features.Products.Commands;

namespace SellWise.Tests.Unit;

/// <summary>
/// Pins the Result contract and the FluentValidation rules that guard the commands.
/// The handlers themselves are covered by OrderCommandHandlerTests / ProductCommandHandlerTests.
/// </summary>
public class ResultAndValidatorTests
{
    [Fact]
    public void Result_Success_HasNoErrors()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Result_Failure_CarriesTheError()
    {
        var error = Error.Validation("Nope");
        var result = Result.Failure(error);

        Assert.True(result.IsFailure);
        Assert.Same(error, result.Errors[0]);
    }

    [Fact]
    public void ResultOfT_ValueThrowsOnFailure()
    {
        var result = Result<int>.Failure(Error.NotFound("missing"));

        Assert.True(result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public async Task CreateOrderValidator_RejectsAnEmptyCart()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), null, null, "offline", 0, 0, null, null,
            Array.Empty<OrderLineInput>(), null);

        var result = await new CreateOrderCommandValidator().ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Please add at least one product to the order.");
    }

    [Fact]
    public async Task CreateOrderValidator_RejectsNonPositiveQuantities()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), null, null, "offline", 0, 0, null, null,
            new[] { new OrderLineInput(Guid.NewGuid(), 0) }, null);

        var result = await new CreateOrderCommandValidator().ValidateAsync(command);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100_001)]
    public async Task RestockValidator_RejectsOutOfRangeQuantities(int quantity)
    {
        var command = new RestockProductCommand(Guid.NewGuid(), Guid.NewGuid(), quantity);

        var result = await new RestockProductCommandValidator().ValidateAsync(command);

        Assert.False(result.IsValid);
    }
}
