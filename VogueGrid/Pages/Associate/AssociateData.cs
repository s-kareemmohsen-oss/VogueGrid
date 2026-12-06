namespace VogueGrid.Pages.Associate;

// Temporary in-memory data for the Sales Associate screens (S01, S02).
// Replace with EF Core / your real data layer when the database is ready.
public record BranchInfo(string Id, string Name, string Address);

public record VariantStock(
    string Sku, string ItemName, string Category, string Color, string Size,
    decimal UnitPrice, int Quantity, int ReorderThreshold)
{
    public bool IsLow => Quantity < ReorderThreshold;
    public string Label => $"{Sku} · {Color} / {Size}";
}

public class OrderLine
{
    public string Sku { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string Variant { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total => Quantity * UnitPrice;
}

public class OrderRecord
{
    public string OrderId { get; set; } = "";
    public string Customer { get; set; } = "";
    public string Type { get; set; } = "Delivery";      // Store pickup / Delivery / Walk-in
    public DateTime Date { get; set; }
    public string Status { get; set; } = "Pending";     // Pending / Processing / Ready / Delivered / Cancelled
    public decimal Total => Lines.Sum(l => l.Total);
    public string Fulfillment { get; set; } = "";
    public string PaymentSummary { get; set; } = "";
    public List<OrderLine> Lines { get; set; } = new();
}

public static class AssociateData
{
    public static readonly string[] OrderStatuses =
        { "Pending", "Processing", "Ready", "Delivered", "Cancelled" };

    public static readonly string[] PaymentMethods = { "Cash", "Card" };

    public static readonly BranchInfo Branch =
        new("BR-01", "Branch 01", "Sample street 10, Sample city");

    public const string AssociateName = "Associate 01";

    public static readonly List<VariantStock> Stock = new()
    {
        new("SKU-001", "Item 01", "Tops",   "Gray", "M", 25m, 4, 5),
        new("SKU-002", "Item 01", "Tops",   "Gray", "L", 25m, 8, 5),
    };

    private static int _nextOrder = 3;

    public static readonly List<OrderRecord> Orders = new()
    {
        new OrderRecord
        {
            OrderId = "ORD-001", Customer = "Customer 01", Type = "Store pickup",
            Date = new DateTime(2026, 10, 15), Status = "Processing",
            Fulfillment = "Customer 01 / Branch 01",
            PaymentSummary = "Cash / Paid (recorded) / PAY-001",
            Lines = { new OrderLine { Sku = "SKU-001", ItemName = "Item 01", Variant = "Gray / M", Quantity = 2, UnitPrice = 25m } }
        },
        new OrderRecord
        {
            OrderId = "ORD-002", Customer = "Customer 02", Type = "Delivery",
            Date = new DateTime(2026, 10, 20), Status = "Delivered",
            Fulfillment = "Delivery / Sample street 01, Sample city",
            PaymentSummary = "Card / Paid (recorded) / PAY-002",
            Lines = { new OrderLine { Sku = "SKU-002", ItemName = "Item 01", Variant = "Gray / L", Quantity = 2, UnitPrice = 25m } }
        },
    };

    public static string NextOrderId() => $"ORD-{_nextOrder++:000}";
}
