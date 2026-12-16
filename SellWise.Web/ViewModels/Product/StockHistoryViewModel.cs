namespace SellWise.Web.ViewModels.Product;

public class StockHistoryViewModel {
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Unit { get; set; } = "pcs";
    public int CurrentStock { get; set; }
    public int LedgerBalance { get; set; }
    public List<StockMovementViewModel> Movements { get; set; } = new();
}

public class StockMovementViewModel {
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int Delta { get; set; }
    public int BalanceAfter { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? UserId { get; set; }
}
