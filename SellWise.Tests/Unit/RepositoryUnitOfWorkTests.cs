using Microsoft.EntityFrameworkCore;
using SellWise.Web.Data.Repositories;
using SellWise.Web.Services;
using SellWise.Web.ViewModels.Customer;

namespace SellWise.Tests.Unit;

/// <summary>
/// CustomerService runs on the Repository + Unit of Work layer: repositories stage changes,
/// one SaveChangesAsync commits them. The store filter is still the caller's job (there are no
/// global query filters), which the second test pins down.
/// </summary>
public class RepositoryUnitOfWorkTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private CustomerService CreateService() => new(new EfUnitOfWork(_db.CreateContext()));

    [Fact]
    public async Task CreateCustomer_CommitsThroughTheUnitOfWork()
    {
        var store = _db.AddStore();

        var customer = await CreateService().CreateCustomerAsync(store.Id,
            new CustomerCreateViewModel { Name = "  Rahim  ", Phone = " 01711 ", Email = " r@example.com " });

        Assert.Equal("Rahim", customer.Name);
        using var check = _db.CreateContext();
        var saved = await check.Customers.SingleAsync();
        Assert.Equal(store.Id, saved.StoreId);
        Assert.Equal("01711", saved.Phone);
    }

    [Fact]
    public async Task UpdateCustomer_InAnotherStore_ReturnsFalseAndChangesNothing()
    {
        var myStore = _db.AddStore("Mine");
        var otherStore = _db.AddStore("Other");
        var customer = _db.AddCustomer(otherStore.Id, "Theirs");

        var updated = await CreateService().UpdateCustomerAsync(myStore.Id, customer.Id,
            new CustomerEditViewModel { Name = "Hijacked" });

        Assert.False(updated);
        using var check = _db.CreateContext();
        Assert.Equal("Theirs", (await check.Customers.SingleAsync()).Name);
    }

    [Fact]
    public async Task EfUnitOfWork_RepositoriesShareOneCommit()
    {
        var store = _db.AddStore();
        var uow = new EfUnitOfWork(_db.CreateContext());

        uow.Customers.Add(new SellWise.Web.Models.Customer { StoreId = store.Id, Name = "Staged" });
        // Nothing is visible to other contexts until the unit of work saves.
        using (var before = _db.CreateContext())
            Assert.Empty(before.Customers);

        await uow.SaveChangesAsync();

        using var check = _db.CreateContext();
        Assert.Single(check.Customers);
    }
}
