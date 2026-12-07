using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Admin
{
    public class ManageCatalogModel : PageModel
    {
        private readonly string _connectionString;

        public ManageCatalogModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        }

        public string AdminEmail { get; set; } = string.Empty;

        [TempData] public string? SuccessMessage { get; set; }
        [TempData] public string? ErrorMessage { get; set; }

        // Filters
        [BindProperty(SupportsGet = true)] public string? CategoryFilter { get; set; }
        [BindProperty(SupportsGet = true)] public string? GenderFilter { get; set; }
        [BindProperty(SupportsGet = true)] public string? SearchTerm { get; set; }
        [BindProperty(SupportsGet = true)] public int? BranchFilter { get; set; }
        [BindProperty(SupportsGet = true)] public bool LowStockOnly { get; set; }

        // Data Lists
        public List<ClothingItemRow> Items { get; set; } = new();
        public List<VariantRow> Variants { get; set; } = new();
        public List<StockRow> Stocks { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public List<BranchOption> Branches { get; set; } = new();

        // Forms
        [BindProperty] public NewItemInput NewItem { get; set; } = new();
        [BindProperty] public NewVariantInput NewVariant { get; set; } = new();
        [BindProperty] public NewStockInput NewStock { get; set; } = new();

        public IActionResult OnGet()
        {
            if (!IsAdmin()) return RedirectToPage("/Index");
            AdminEmail = HttpContext.Session.GetString("UserName") ?? "Admin";

            if (string.IsNullOrWhiteSpace(_connectionString))
            {
                ErrorMessage = "Database connection string 'DefaultConnection' is missing in appsettings.json.";
                return Page();
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                LoadFilters(conn);
                LoadClothingItems(conn);
                LoadVariants(conn);
                LoadStocks(conn);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Database error while loading catalog: {ex.Message}";
            }

            return Page();
        }

        public IActionResult OnPostAddItem()
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            if (string.IsNullOrWhiteSpace(NewItem.ItemName) ||
                string.IsNullOrWhiteSpace(NewItem.Category) ||
                string.IsNullOrWhiteSpace(NewItem.Supplier) ||
                NewItem.BasePrice < 0 ||
                (NewItem.Gender != "M" && NewItem.Gender != "F"))
            {
                ErrorMessage = "All item fields are required; Base Price must be >= 0 and Gender must be 'M' or 'F'.";
                return RedirectToPage();
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                int nextId;
                using (var idCmd = new SqlCommand("SELECT ISNULL(MAX(Item_ID), 0) + 1 FROM Clothing_Item;", conn))
                {
                    nextId = Convert.ToInt32(idCmd.ExecuteScalar());
                }

                const string sql = @"
                    INSERT INTO Clothing_Item (Item_ID, Item_Name, Category, Supplier, Base_Price, Gender)
                    VALUES (@ItemID, @ItemName, @Category, @Supplier, @BasePrice, @Gender);";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@ItemID", nextId);
                cmd.Parameters.AddWithValue("@ItemName", NewItem.ItemName.Trim());
                cmd.Parameters.AddWithValue("@Category", NewItem.Category.Trim());
                cmd.Parameters.AddWithValue("@Supplier", NewItem.Supplier.Trim());
                cmd.Parameters.AddWithValue("@BasePrice", NewItem.BasePrice);
                cmd.Parameters.AddWithValue("@Gender", NewItem.Gender);
                cmd.ExecuteNonQuery();

                SuccessMessage = $"Added clothing item #{nextId}: {NewItem.ItemName.Trim()}.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Failed to add item: {ex.Message}";
            }

            return RedirectToPage();
        }

        public IActionResult OnPostUpdateItemPrice(int itemId, decimal basePrice)
        {
            if (!IsAdmin()) return RedirectToPage("/Index");
            if (basePrice < 0)
            {
                ErrorMessage = "Base Price cannot be negative.";
                return RedirectToPage();
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var cmd = new SqlCommand("UPDATE Clothing_Item SET Base_Price = @BasePrice WHERE Item_ID = @ItemID;", conn);
                cmd.Parameters.AddWithValue("@BasePrice", basePrice);
                cmd.Parameters.AddWithValue("@ItemID", itemId);
                cmd.ExecuteNonQuery();
                SuccessMessage = $"Updated price for Item #{itemId} to EGP {basePrice:N2}.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Failed to update price: {ex.Message}";
            }

            return RedirectToPage();
        }

        public IActionResult OnPostDeleteItem(int itemId)
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var cmd = new SqlCommand("DELETE FROM Clothing_Item WHERE Item_ID = @ItemID;", conn);
                cmd.Parameters.AddWithValue("@ItemID", itemId);
                cmd.ExecuteNonQuery();
                SuccessMessage = $"Deleted clothing item #{itemId}.";
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                ErrorMessage = $"Cannot delete Item #{itemId} while it still has variants, stock, orders, or reviews.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Delete failed: {ex.Message}";
            }

            return RedirectToPage();
        }

        public IActionResult OnPostAddVariant()
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            if (string.IsNullOrWhiteSpace(NewVariant.Sku) ||
                NewVariant.ItemId <= 0 ||
                string.IsNullOrWhiteSpace(NewVariant.Color) ||
                string.IsNullOrWhiteSpace(NewVariant.ItemSize))
            {
                ErrorMessage = "SKU, Item, Color, and Size are all required.";
                return RedirectToPage();
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                const string sql = @"
                    INSERT INTO Product_Variant (SKU, Item_ID, Color, Item_Size)
                    VALUES (@SKU, @ItemID, @Color, @ItemSize);";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@SKU", NewVariant.Sku.Trim().ToUpper());
                cmd.Parameters.AddWithValue("@ItemID", NewVariant.ItemId);
                cmd.Parameters.AddWithValue("@Color", NewVariant.Color.Trim());
                cmd.Parameters.AddWithValue("@ItemSize", NewVariant.ItemSize.Trim().ToUpper());
                cmd.ExecuteNonQuery();
                SuccessMessage = $"Added SKU variant {NewVariant.Sku.Trim().ToUpper()}.";
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ErrorMessage = $"SKU '{NewVariant.Sku.Trim().ToUpper()}' already exists.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Failed to add variant: {ex.Message}";
            }

            return RedirectToPage();
        }

        public IActionResult OnPostAddStock()
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            if (NewStock.BranchId <= 0 || string.IsNullOrWhiteSpace(NewStock.Sku) ||
                NewStock.QuantityInStock < 0 || NewStock.ReorderThreshold < 0)
            {
                ErrorMessage = "Select a branch and SKU with non-negative quantity and reorder threshold.";
                return RedirectToPage();
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                const string sql = @"
                    INSERT INTO Stocks (Branch_ID, SKU, Quantity_In_Stock, Reorder_Threshold)
                    VALUES (@BranchID, @SKU, @Qty, @Threshold);";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@BranchID", NewStock.BranchId);
                cmd.Parameters.AddWithValue("@SKU", NewStock.Sku.Trim());
                cmd.Parameters.AddWithValue("@Qty", NewStock.QuantityInStock);
                cmd.Parameters.AddWithValue("@Threshold", NewStock.ReorderThreshold);
                cmd.ExecuteNonQuery();
                SuccessMessage = $"Added stock record for {NewStock.Sku} at Branch #{NewStock.BranchId}.";
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ErrorMessage = "That SKU already has a stock record at the selected branch. Use the inline Update button below.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Failed to add stock record: {ex.Message}";
            }

            return RedirectToPage();
        }

        public IActionResult OnPostUpdateStock(int branchId, string sku, int quantityInStock, int reorderThreshold)
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            if (quantityInStock < 0 || reorderThreshold < 0)
            {
                ErrorMessage = "Quantity and Reorder Threshold must be >= 0.";
                return RedirectToPage(new { BranchFilter, LowStockOnly });
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                const string sql = @"
                    UPDATE Stocks
                    SET Quantity_In_Stock = @Qty, Reorder_Threshold = @Threshold
                    WHERE Branch_ID = @BranchID AND SKU = @SKU;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Qty", quantityInStock);
                cmd.Parameters.AddWithValue("@Threshold", reorderThreshold);
                cmd.Parameters.AddWithValue("@BranchID", branchId);
                cmd.Parameters.AddWithValue("@SKU", sku);
                cmd.ExecuteNonQuery();
                SuccessMessage = $"Updated stock for {sku} at Branch #{branchId} (Qty: {quantityInStock}, Threshold: {reorderThreshold}).";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Failed to update stock: {ex.Message}";
            }

            return RedirectToPage(new { BranchFilter, LowStockOnly });
        }

        private bool IsAdmin() =>
            string.Equals(HttpContext.Session.GetString("UserRole"), "Admin", StringComparison.OrdinalIgnoreCase);

        private void LoadFilters(SqlConnection conn)
        {
            using (var cmd = new SqlCommand("SELECT DISTINCT Category FROM Clothing_Item ORDER BY Category;", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read()) Categories.Add(r.GetString(0));
            }

            using (var cmd = new SqlCommand("SELECT Branch_ID, Branch_Name FROM Store_Branch ORDER BY Branch_Name;", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read()) Branches.Add(new BranchOption { BranchId = r.GetInt32(0), BranchName = r.GetString(1) });
            }
        }

        private void LoadClothingItems(SqlConnection conn)
        {
            const string sql = @"
                SELECT
                    CI.Item_ID,
                    CI.Item_Name,
                    CI.Category,
                    CI.Supplier,
                    CI.Base_Price,
                    CI.Gender,
                    (SELECT COUNT(*) FROM Product_Variant PV WHERE PV.Item_ID = CI.Item_ID) AS Variant_Count,
                    ISNULL((SELECT SUM(S.Quantity_In_Stock)
                            FROM Product_Variant PV
                            JOIN Stocks S ON PV.SKU = S.SKU
                            WHERE PV.Item_ID = CI.Item_ID), 0) AS Total_Stock
                FROM Clothing_Item CI
                WHERE (@Category IS NULL OR CI.Category = @Category)
                  AND (@Gender IS NULL OR CI.Gender = @Gender)
                  AND (@Search IS NULL OR CI.Item_Name LIKE '%' + @Search + '%' OR CI.Supplier LIKE '%' + @Search + '%')
                ORDER BY CI.Item_ID;";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Category", string.IsNullOrWhiteSpace(CategoryFilter) ? DBNull.Value : CategoryFilter);
            cmd.Parameters.AddWithValue("@Gender", string.IsNullOrWhiteSpace(GenderFilter) ? DBNull.Value : GenderFilter);
            cmd.Parameters.AddWithValue("@Search", string.IsNullOrWhiteSpace(SearchTerm) ? DBNull.Value : SearchTerm.Trim());

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                Items.Add(new ClothingItemRow
                {
                    ItemId = r.GetInt32(0),
                    ItemName = r.GetString(1),
                    Category = r.GetString(2),
                    Supplier = r.GetString(3),
                    BasePrice = r.GetDecimal(4),
                    Gender = r.GetString(5),
                    VariantCount = r.GetInt32(6),
                    TotalStock = r.GetInt32(7)
                });
            }
        }

        private void LoadVariants(SqlConnection conn)
        {
            const string sql = @"
                SELECT PV.SKU, PV.Item_ID, CI.Item_Name, PV.Color, PV.Item_Size, CI.Base_Price
                FROM Product_Variant PV
                JOIN Clothing_Item CI ON PV.Item_ID = CI.Item_ID
                ORDER BY PV.Item_ID, PV.SKU;";

            using var cmd = new SqlCommand(sql, conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                Variants.Add(new VariantRow
                {
                    Sku = r.GetString(0),
                    ItemId = r.GetInt32(1),
                    ItemName = r.GetString(2),
                    Color = r.GetString(3),
                    ItemSize = r.GetString(4),
                    BasePrice = r.GetDecimal(5)
                });
            }
        }

        private void LoadStocks(SqlConnection conn)
        {
            const string sql = @"
                SELECT
                    S.Branch_ID, SB.Branch_Name, S.SKU, CI.Item_Name,
                    PV.Color, PV.Item_Size, S.Quantity_In_Stock, S.Reorder_Threshold
                FROM Stocks S
                JOIN Store_Branch SB ON S.Branch_ID = SB.Branch_ID
                JOIN Product_Variant PV ON S.SKU = PV.SKU
                JOIN Clothing_Item CI ON PV.Item_ID = CI.Item_ID
                WHERE (@BranchID IS NULL OR S.Branch_ID = @BranchID)
                  AND (@LowOnly = 0 OR S.Quantity_In_Stock <= S.Reorder_Threshold)
                ORDER BY (CASE WHEN S.Quantity_In_Stock <= S.Reorder_Threshold THEN 0 ELSE 1 END), SB.Branch_Name, S.SKU;";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BranchID", (object?)BranchFilter ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@LowOnly", LowStockOnly ? 1 : 0);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                Stocks.Add(new StockRow
                {
                    BranchId = r.GetInt32(0),
                    BranchName = r.GetString(1),
                    Sku = r.GetString(2),
                    ItemName = r.GetString(3),
                    Color = r.GetString(4),
                    ItemSize = r.GetString(5),
                    QuantityInStock = r.GetInt32(6),
                    ReorderThreshold = r.GetInt32(7)
                });
            }
        }

        public class BranchOption { public int BranchId { get; set; } public string BranchName { get; set; } = string.Empty; }

        public class ClothingItemRow
        {
            public int ItemId { get; set; }
            public string ItemName { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Supplier { get; set; } = string.Empty;
            public decimal BasePrice { get; set; }
            public string Gender { get; set; } = string.Empty;
            public int VariantCount { get; set; }
            public int TotalStock { get; set; }
        }

        public class VariantRow
        {
            public string Sku { get; set; } = string.Empty;
            public int ItemId { get; set; }
            public string ItemName { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string ItemSize { get; set; } = string.Empty;
            public decimal BasePrice { get; set; }
        }

        public class StockRow
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; } = string.Empty;
            public string Sku { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string ItemSize { get; set; } = string.Empty;
            public int QuantityInStock { get; set; }
            public int ReorderThreshold { get; set; }
            public bool IsLowStock => QuantityInStock <= ReorderThreshold;
        }

        public class NewItemInput
        {
            public string ItemName { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Supplier { get; set; } = string.Empty;
            public decimal BasePrice { get; set; }
            public string Gender { get; set; } = "M";
        }

        public class NewVariantInput
        {
            public int ItemId { get; set; }
            public string Sku { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string ItemSize { get; set; } = "M";
        }

        public class NewStockInput
        {
            public int BranchId { get; set; }
            public string Sku { get; set; } = string.Empty;
            public int QuantityInStock { get; set; } = 20;
            public int ReorderThreshold { get; set; } = 8;
        }
    }
}
