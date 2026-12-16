using SellWise.Application.Features.Reports;
using SellWise.Domain.Entities;
using SellWise.Domain.Orders;
using SellWise.Infrastructure.Data;
using System.Text;

namespace SellWise.Tests.Unit;

public class ProfitReportTests : IDisposable {
    private readonly TestDb _db = new();

    [Fact]
    public async Task Totals_OnlyCountSalesInsideTheWindow() {
        var store = _db.AddStore();
        var product = AddProduct(store.Id, "Widget", stock: 10, cost: 60m, price: 100m);

        AddSale(store.Id, product, quantity: 2, DateTime.UtcNow.AddDays(-5));
        AddSale(store.Id, product, quantity: 1, DateTime.UtcNow.AddDays(-40));
        AddSale(store.Id, product, quantity: 3, DateTime.UtcNow.AddDays(-2), OrderStatus.Cancelled);

        using var db = _db.CreateContext();
        var report = await new ProfitReportReader(db).GetAsync(
            store.Id, DateTime.UtcNow.AddDays(-30), 30);

        Assert.Equal(1, report.Orders);
        Assert.Equal(2, report.UnitsSold);
        Assert.Equal(200m, report.Revenue);
        Assert.Equal(120m, report.CostOfGoodsSold);
        Assert.Equal(80m, report.GrossProfit);
        Assert.Equal(40m, report.MarginPercent);

        var row = Assert.Single(report.Products);
        Assert.Equal("Widget", row.ProductName);
        Assert.Equal(2, row.UnitsSold);
        Assert.Equal(200m, row.Revenue);
        Assert.Equal(120m, row.CostOfGoodsSold);
        Assert.Equal(80m, row.GrossProfit);
        Assert.Equal(40m, row.MarginPercent);
        Assert.Equal(10, row.StockQuantity);
        Assert.Equal(600m, row.StockValueAtCost);
    }

    [Fact]
    public async Task InventoriesActiveProductsAndFindsDeadStock() {
        var store = _db.AddStore();
        var dead = AddProduct(store.Id, "Dead", stock: 10, cost: 50m, price: 100m);
        var sold = AddProduct(store.Id, "Sold", stock: 5, cost: 20m, price: 40m);
        AddProduct(store.Id, "Inactive", stock: 7, cost: 10m, price: 20m, isActive: false);

        AddSale(store.Id, sold, quantity: 1, DateTime.UtcNow.AddDays(-2));

        using var db = _db.CreateContext();
        var report = await new ProfitReportReader(db).GetAsync(
            store.Id, DateTime.UtcNow.AddDays(-30), 30);

        Assert.Equal(600m, report.InventoryValueAtCost);
        Assert.Equal(1200m, report.InventoryValueAtRetail);

        var row = Assert.Single(report.Products);
        Assert.Equal("Sold", row.ProductName);
        Assert.Equal(5, row.StockQuantity);
        Assert.Equal(100m, row.StockValueAtCost);

        var deadStock = Assert.Single(report.DeadStock);
        Assert.Equal(dead.Name, deadStock.ProductName);
        Assert.Equal(10, deadStock.StockQuantity);
        Assert.Equal(500m, deadStock.StockValueAtCost);
    }

    [Fact]
    public void Csv_EscapesCommasAndQuotesAndUsesInvariantNumbers() {
        var report = new ProfitReportDto(
            30,
            DateTime.UtcNow.AddDays(-30),
            DateTime.UtcNow,
            1,
            2,
            200.5m,
            120.25m,
            80.25m,
            40m,
            0m,
            0m,
            [new ProductProfitDto("Widget, \"Large\"", 2, 200.5m, 120.25m, 80.25m, 40m, 5, 100m)],
            []);

        var csv = Encoding.UTF8.GetString(ProfitReportCsv.Generate(report));

        Assert.StartsWith("﻿Product,Units Sold,Revenue,COGS,Gross Profit,Margin %,Stock Quantity,Stock Value (Cost)", csv);
        Assert.Contains("\"Widget, \"\"Large\"\"\",2,200.50,120.25,80.25,40.0,5,100.00", csv);
    }

    private Product AddProduct(
        Guid storeId,
        string name,
        int stock,
        decimal cost,
        decimal price,
        bool isActive = true) {
        using var db = _db.CreateContext();
        var product = new Product {
            StoreId = storeId,
            Name = name,
            StockQuantity = stock,
            CostPrice = cost,
            SellingPrice = price,
            IsActive = isActive
        };
        db.Products.Add(product);
        db.SaveChanges();
        return product;
    }

    private void AddSale(
        Guid storeId,
        Product product,
        int quantity,
        DateTime orderDate,
        string status = OrderStatus.Completed) {
        using var db = _db.CreateContext();
        var order = new Order {
            StoreId = storeId,
            OrderNumber = $"TEST-{Guid.NewGuid():N}",
            Status = status,
            OrderType = OrderType.Offline,
            OrderDate = orderDate,
            Total = product.SellingPrice * quantity,
            Items = {
                new OrderItem {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.SellingPrice,
                    CostPrice = product.CostPrice,
                    Quantity = quantity
                }
            }
        };
        db.Orders.Add(order);
        db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();
}
