using MediatR;
using SellWise.Web.Services;

namespace SellWise.Web.Application.Products;

public sealed record RestockResult(bool Success, int NewStock, string Message);

/// <summary>
/// Write side (command): add stock to a product. The atomic increment and stock cap stay in
/// <see cref="IProductService.RestockProductAsync"/>.
/// </summary>
public sealed record RestockProductCommand(Guid StoreId, Guid ProductId, int Quantity) : IRequest<RestockResult>;

public sealed class RestockProductCommandHandler : IRequestHandler<RestockProductCommand, RestockResult>
{
    private readonly IProductService _products;

    public RestockProductCommandHandler(IProductService products) => _products = products;

    public async Task<RestockResult> Handle(RestockProductCommand request, CancellationToken cancellationToken)
    {
        var (success, newStock, message) =
            await _products.RestockProductAsync(request.StoreId, request.ProductId, request.Quantity);
        return new RestockResult(success, newStock, message);
    }
}
