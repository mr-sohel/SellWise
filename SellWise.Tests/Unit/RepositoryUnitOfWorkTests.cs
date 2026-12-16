using Microsoft.EntityFrameworkCore;
using SellWise.Application.Features.Customers;
using SellWise.Application.Features.Customers.Commands;
using SellWise.Domain.Entities;
using SellWise.Infrastructure.Data;

namespace SellWise.Tests.Unit;

/// <summary>
/// Customer commands run on the Repository + Unit of Work layer: repositories stage changes,
/// one SaveAsync commits them. The store filter is still the caller's job (there are no
/// global query filters), which the second test pins down.
/// </summary>
public class RepositoryUnitOfWorkTests : IDisposable {
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private CreateCustomerCommandHandler CreateHandler() =>
        new(_db.CreateUnitOfWork());

    private UpdateCustomerCommandHandler UpdateHandler() =>
        new(_db.CreateUnitOfWork());

    [Fact]
    public async Task CreateCustomer_CommitsThroughTheUnitOfWork() {
        var store = _db.AddStore();

        var result = await CreateHandler().Handle(
            new CreateCustomerCommand(store.Id, "  Rahim  ", " 01711 ", " r@example.com ", null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        using var check = _db.CreateContext();
        var saved = await check.Customers.SingleAsync();
        Assert.Equal(store.Id, saved.StoreId);
        Assert.Equal("Rahim", saved.Name);
        Assert.Equal("01711", saved.Phone);
    }

    [Fact]
    public async Task UpdateCustomer_InAnotherStore_ReturnsNotFoundAndChangesNothing() {
        var myStore = _db.AddStore("Mine");
        var otherStore = _db.AddStore("Other");
        var customer = _db.AddCustomer(otherStore.Id, "Theirs");

        var result = await UpdateHandler().Handle(
            new UpdateCustomerCommand(myStore.Id, customer.Id,
                new CustomerDetailsData("Hijacked", null, null, null)),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("NotFound", result.Errors[0].Code);
        using var check = _db.CreateContext();
        Assert.Equal("Theirs", (await check.Customers.SingleAsync()).Name);
    }

    [Fact]
    public async Task EfUnitOfWork_RepositoriesShareOneCommit() {
        var store = _db.AddStore();
        var uow = _db.CreateUnitOfWork();

        uow.Customers.Add(new Customer { StoreId = store.Id, Name = "Staged" });
        // Nothing is visible to other contexts until the unit of work saves.
        using (var before = _db.CreateContext())
            Assert.Empty(before.Customers);

        await uow.SaveAsync(CancellationToken.None);

        using var check = _db.CreateContext();
        Assert.Single(check.Customers);
    }
}
