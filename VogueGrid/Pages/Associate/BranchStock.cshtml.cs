using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Associate;

public class BranchStockModel : PageModel
{
    private readonly string _connectionString;

    public BranchStockModel(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
    }

    // ---- Filters (GET) ----
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }
    [BindProperty(SupportsGet = true)] public string? Variant { get; set; }
    [BindProperty(SupportsGet = true)] public string? Size { get; set; }
    [BindProperty(SupportsGet = true)] public string? Color { get; set; }

    public string BranchName { get; private set; } = string.Empty;
    public string? ErrorMessage { get; private set; }

    // Every stock row of the branch (feeds the dropdowns) and the filtered rows (feeds the table)
    public List<StockRow> Variants { get; private set; } = new();
    public List<StockRow> Rows { get; private set; } = new();
    public List<string> Categories { get; private set; } = new();
    public List<string> Sizes { get; private set; } = new();
    public List<string> Colors { get; private set; } = new();

    // Read-only page: sales associates can view stock but not edit it (admins only).
    public IActionResult OnGet()
    {
        if (!string.Equals(HttpContext.Session.GetString("UserRole"), "Associate", StringComparison.OrdinalIgnoreCase))
            return RedirectToPage("/Index");

        // BranchID is stored in the session at login (see Index.cshtml.cs)
        var branchId = HttpContext.Session.GetInt32("BranchID");
        if (branchId == null)
            return RedirectToPage("/Index");

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            ErrorMessage = "Database connection string 'DefaultConnection' is missing in appsettings.json.";
            return Page();
        }

        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            LoadBranchName(conn, branchId.Value);
            LoadStock(conn, branchId.Value);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Database error while loading branch stock: {ex.Message}";
        }

        return Page();
    }

    private void LoadBranchName(SqlConnection conn, int branchId)
    {
        using var cmd = new SqlCommand("SELECT Branch_Name FROM Store_Branch WHERE Branch_ID = @BranchID;", conn);
        cmd.Parameters.AddWithValue("@BranchID", branchId);
        BranchName = cmd.ExecuteScalar()?.ToString() ?? $"Branch #{branchId}";
    }

    private void LoadStock(SqlConnection conn, int branchId)
    {
        const string sql = @"
            SELECT S.SKU, CI.Item_Name, CI.Category, PV.Color, PV.Item_Size,
                   S.Quantity_In_Stock, S.Reorder_Threshold
            FROM Stocks S
            JOIN Product_Variant PV ON S.SKU = PV.SKU
            JOIN Clothing_Item CI ON PV.Item_ID = CI.Item_ID
            WHERE S.Branch_ID = @BranchID
            ORDER BY S.SKU;";

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@BranchID", branchId);

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            Variants.Add(new StockRow
            {
                Sku = r.GetString(0),
                ItemName = r.IsDBNull(1) ? "" : r.GetString(1),
                Category = r.IsDBNull(2) ? "Uncategorized" : r.GetString(2),
                Color = r.IsDBNull(3) ? "-" : r.GetString(3),
                Size = r.IsDBNull(4) ? "-" : r.GetString(4),
                Quantity = r.IsDBNull(5) ? 0 : r.GetInt32(5),
                ReorderThreshold = r.IsDBNull(6) ? 0 : r.GetInt32(6)
            });
        }

        // Dropdown options come from the whole branch stock
        Categories = Variants.Select(v => v.Category).Distinct().OrderBy(x => x).ToList();
        Sizes = Variants.Select(v => v.Size).Distinct().OrderBy(x => x).ToList();
        Colors = Variants.Select(v => v.Color).Distinct().OrderBy(x => x).ToList();

        // Apply the filters the associate chose
        var q = Variants.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(Category)) q = q.Where(s => s.Category == Category);
        if (!string.IsNullOrWhiteSpace(Variant)) q = q.Where(s => s.Sku == Variant);
        if (!string.IsNullOrWhiteSpace(Size)) q = q.Where(s => s.Size == Size);
        if (!string.IsNullOrWhiteSpace(Color)) q = q.Where(s => s.Color == Color);
        Rows = q.ToList();
    }

    public class StockRow
    {
        public string Sku { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int ReorderThreshold { get; set; }

        // Same rule as the Admin dashboard's "low stock" count (quantity <= threshold)
        public bool IsLow => Quantity <= ReorderThreshold;
        public string Label => $"{Sku} · {ItemName} ({Color} / {Size})";
    }
}