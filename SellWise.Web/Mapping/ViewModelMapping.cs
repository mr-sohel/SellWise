using SellWise.Application.Features.Alerts;
using SellWise.Application.Features.Customers;
using SellWise.Application.Features.Dashboard;
using SellWise.Application.Features.Orders;
using SellWise.Application.Features.Products;
using SellWise.Application.Features.Reports;
using SellWise.Application.Features.Settings;
using SellWise.Web.ViewModels.Alert;
using SellWise.Web.ViewModels.Customer;
using SellWise.Web.ViewModels.Dashboard;
using SellWise.Web.ViewModels.Order;
using SellWise.Web.ViewModels.Product;
using SellWise.Web.ViewModels.Report;
using SellWise.Web.ViewModels.Settings;

namespace SellWise.Web.Mapping;

/// <summary>Manual DTO → view-model mapping. View models stay presentation-only.</summary>
public static class ViewModelMapping {
    public static OrderViewModel ToViewModel(this OrderListItemDto dto) => new() {
        Id = dto.Id,
        OrderNumber = dto.OrderNumber,
        CustomerName = dto.CustomerName,
        CustomerPhone = dto.CustomerPhone,
        OrderDate = dto.OrderDate,
        Total = dto.Total,
        Status = dto.Status,
        OrderType = dto.OrderType,
        SalespersonName = dto.SalespersonName
    };

    public static OrderDetailsViewModel ToViewModel(this OrderDetailsDto dto) => new() {
        Id = dto.Id,
        OrderNumber = dto.OrderNumber,
        Status = dto.Status,
        OrderType = dto.OrderType,
        SalespersonName = dto.SalespersonName,
        OrderDate = dto.OrderDate,
        Total = dto.Total,
        DeliveryCharge = dto.DeliveryCharge,
        Discount = dto.Discount,
        Notes = dto.Notes,
        CustomerName = dto.CustomerName,
        CustomerPhone = dto.CustomerPhone,
        CustomerEmail = dto.CustomerEmail,
        CustomerAddress = dto.CustomerAddress,
        StoreName = dto.StoreName,
        Currency = dto.Currency,
        Items = dto.Items.Select(i => new OrderDetailItemViewModel {
            ProductName = i.ProductName,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            LineTotal = i.LineTotal
        }).ToList()
    };

    public static ProductViewModel ToViewModel(this ProductListItemDto dto) => new() {
        Id = dto.Id,
        Name = dto.Name,
        Sku = dto.Sku,
        SellingPrice = dto.SellingPrice,
        StockQuantity = dto.StockQuantity,
        LowStockThreshold = dto.LowStockThreshold,
        Unit = dto.Unit
    };

    public static ProductFormViewModel ToFormViewModel(this ProductEditDto dto) => new() {
        Id = dto.Id,
        Version = dto.Version,
        Name = dto.Name,
        Sku = dto.Sku,
        Category = dto.Category,
        CostPrice = dto.CostPrice,
        SellingPrice = dto.SellingPrice,
        StockQuantity = dto.StockQuantity,
        LowStockThreshold = dto.LowStockThreshold,
        Unit = dto.Unit
    };

    public static StockHistoryViewModel ToStockHistoryViewModel(this ProductStockHistoryDto dto) => new() {
        ProductId = dto.ProductId,
        ProductName = dto.ProductName,
        Unit = dto.Unit,
        CurrentStock = dto.CurrentStock,
        LedgerBalance = dto.LedgerBalance,
        Movements = dto.Movements.Select(m => new StockMovementViewModel {
            Id = m.Id,
            CreatedAt = m.CreatedAt,
            Reason = m.Reason,
            Delta = m.Delta,
            BalanceAfter = m.BalanceAfter,
            ReferenceId = m.ReferenceId,
            UserId = m.UserId
        }).ToList()
    };

    public static CustomerViewModel ToViewModel(this CustomerListItemDto dto) => new() {
        Id = dto.Id,
        Name = dto.Name,
        Phone = dto.Phone,
        Email = dto.Email,
        TotalOrders = dto.TotalOrders,
        TotalSpent = dto.TotalSpent,
        LastOrderDate = dto.LastOrderDate
    };

    public static CustomerEditViewModel ToEditViewModel(this CustomerEditDto dto) => new() {
        Id = dto.Id,
        Name = dto.Name,
        Phone = dto.Phone,
        Email = dto.Email,
        Address = dto.Address
    };

    public static AlertViewModel ToViewModel(this AlertDto dto) => new() {
        Id = dto.Id,
        ProductId = dto.ProductId,
        ProductName = dto.ProductName,
        Type = dto.Type,
        Message = dto.Message,
        Severity = dto.Severity,
        IsRead = dto.IsRead,
        CreatedAt = dto.CreatedAt
    };

    public static ReportViewModel ToViewModel(this SalesSummaryDto dto) => new() {
        TotalOrders = dto.TotalOrders,
        TotalRevenue = dto.TotalRevenue
    };

    public static ProfitReportViewModel ToViewModel(this ProfitReportDto dto) => new() {
        Days = dto.Days,
        Orders = dto.Orders,
        UnitsSold = dto.UnitsSold,
        Revenue = dto.Revenue,
        CostOfGoodsSold = dto.CostOfGoodsSold,
        GrossProfit = dto.GrossProfit,
        MarginPercent = dto.MarginPercent,
        InventoryValueAtCost = dto.InventoryValueAtCost,
        InventoryValueAtRetail = dto.InventoryValueAtRetail,
        Products = dto.Products.Select(p => new ProductProfitRowViewModel {
            ProductName = p.ProductName,
            UnitsSold = p.UnitsSold,
            Revenue = p.Revenue,
            CostOfGoodsSold = p.CostOfGoodsSold,
            GrossProfit = p.GrossProfit,
            MarginPercent = p.MarginPercent,
            StockQuantity = p.StockQuantity,
            StockValueAtCost = p.StockValueAtCost
        }).ToList(),
        DeadStock = dto.DeadStock.Select(d => new DeadStockRowViewModel {
            ProductName = d.ProductName,
            StockQuantity = d.StockQuantity,
            StockValueAtCost = d.StockValueAtCost
        }).ToList()
    };

    public static ProfileViewModel ToViewModel(this ProfileDto dto) => new() {
        Email = dto.Email,
        StoreName = dto.StoreName,
        OwnerName = dto.OwnerName,
        Role = dto.Role
    };

    public static StaffMemberViewModel ToViewModel(this StaffMemberDto dto) => new() {
        UserId = dto.UserId,
        Email = dto.Email,
        FullName = dto.FullName,
        Role = dto.Role,
        JoinedAt = dto.JoinedAt
    };

    public static DashboardViewModel ToViewModel(this DashboardOverviewDto dto) => new() {
        TotalRevenue = dto.TotalRevenue,
        TotalOrders = dto.TotalOrders,
        AvgOrderValue = dto.AvgOrderValue,
        RevenueGrowth = dto.RevenueGrowth,
        LowStockCount = dto.LowStockCount,
        RevenueTrend = dto.RevenueTrend.Select(p => new RevenuePoint {
            Date = p.Date.ToString("MMM dd"),
            Revenue = p.Revenue
        }).ToList(),
        CategorySales = dto.CategorySales.Select(p => new CategorySalesPoint {
            Category = p.Category,
            Revenue = p.Revenue,
            Percentage = p.Percentage
        }).ToList(),
        TopPerformers = dto.TopPerformers.Select(p => new ProductPerformancePoint {
            ProductName = p.ProductName,
            Revenue = p.Revenue,
            Rank = p.Rank
        }).ToList(),
        NeedsAttention = dto.NeedsAttention.Select(p => new ProductAttentionPoint {
            ProductId = p.ProductId,
            ProductName = p.ProductName,
            Stock = p.Stock,
            Threshold = p.Threshold,
            Revenue = p.Revenue,
            Rank = p.Rank,
            Unit = p.Unit,
            SuggestedRestockQty = p.SuggestedRestockQty
        }).ToList()
    };
}
