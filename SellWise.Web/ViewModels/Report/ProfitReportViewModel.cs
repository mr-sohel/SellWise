namespace SellWise.Web.ViewModels.Report;

public class ProfitReportViewModel {
    public int Days { get; set; }
    public int Orders { get; set; }
    public int UnitsSold { get; set; }
    public decimal Revenue { get; set; }
    public decimal CostOfGoodsSold { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal MarginPercent { get; set; }
    public decimal InventoryValueAtCost { get; set; }
    public decimal InventoryValueAtRetail { get; set; }
    public IReadOnlyList<ProductProfitRowViewModel> Products { get; set; } = [];
    public IReadOnlyList<DeadStockRowViewModel> DeadStock { get; set; } = [];
}

public class ProductProfitRowViewModel {
    public string ProductName { get; set; } = string.Empty;
    public int UnitsSold { get; set; }
    public decimal Revenue { get; set; }
    public decimal CostOfGoodsSold { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal MarginPercent { get; set; }
    public int StockQuantity { get; set; }
    public decimal StockValueAtCost { get; set; }
}

public class DeadStockRowViewModel {
    public string ProductName { get; set; } = string.Empty;
    public int StockQuantity { get; set; }
    public decimal StockValueAtCost { get; set; }
}
