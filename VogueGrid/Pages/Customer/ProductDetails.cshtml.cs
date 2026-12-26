using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace VogueGrid.Pages.Customer
{
    public class ProductDetailsModel : PageModel
    {
        private readonly IConfiguration _config;
        private const string CartSessionKey = "VogueGridCart";

        public ProductDetailsModel(IConfiguration config)
        {
            _config = config;
        }

        public ItemInfo? Item { get; set; }
        public List<VariantInfo> Variants { get; } = new();
        public List<ReviewInfo> Reviews { get; } = new();

        public List<string> Sizes => Variants.Select(v => v.Size).Distinct().ToList();
        public List<string> Colors => Variants.Select(v => v.Color).Distinct().ToList();

        public IActionResult OnGet(int? id)
        {
            if (id == null) return RedirectToPage("/Customer/Catalog");

            using var conn = new SqlConnection(_config.GetConnectionString("VogueGridDB"));
            conn.Open();

            // 1) The item
            const string itemSql = @"
                SELECT Item_ID, Item_Name, Category, Gender, Base_Price, Supplier
                FROM Clothing_Item
                WHERE Item_ID = @Id;";

            using (var cmd = new SqlCommand(itemSql, conn))
            {
                cmd.Parameters.AddWithValue("@Id", id.Value);
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    Item = new ItemInfo
                    {
                        Id = r.GetInt32(0),
                        Name = r.GetString(1),
                        Category = r.GetString(2),
                        Gender = r.GetString(3),
                        BasePrice = r.GetDecimal(4),
                        Supplier = r.GetString(5)
                    };
                }
            }

            if (Item == null) return NotFound();

            // 2) Variants + stock per branch (one row per variant/branch)
            const string variantSql = @"
                SELECT v.SKU, v.Item_Size, v.Color, b.Branch_Name, s.Quantity_In_Stock
                FROM Product_Variant v
                LEFT JOIN Stocks s       ON s.SKU = v.SKU AND s.Quantity_In_Stock > 0
                LEFT JOIN Store_Branch b ON b.Branch_ID = s.Branch_ID
                WHERE v.Item_ID = @Id
                ORDER BY v.SKU, b.Branch_Name;";

            using (var cmd = new SqlCommand(variantSql, conn))
            {
                cmd.Parameters.AddWithValue("@Id", id.Value);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var sku = r.GetString(0);
                    var variant = Variants.FirstOrDefault(v => v.Sku == sku);
                    if (variant == null)
                    {
                        variant = new VariantInfo
                        {
                            Sku = sku,
                            Size = r.GetString(1),
                            Color = r.GetString(2)
                        };
                        Variants.Add(variant);
                    }

                    if (!r.IsDBNull(3))
                    {
                        int qty = r.GetInt32(4);
                        variant.Units += qty;
                        variant.Branches.Add($"{qty} units · {r.GetString(3)}");
                    }
                }
            }

            // 3) Reviews (customer name comes from Account)
            const string reviewSql = @"
                SELECT a.First_Name, a.Last_Name, rv.Rating_Stars, rv.Comment_Text, rv.Review_Date
                FROM Review rv
                JOIN Account a ON a.Account_ID = rv.Customer_ID
                WHERE rv.Item_ID = @Id
                ORDER BY rv.Review_Date DESC;";

            using (var cmd = new SqlCommand(reviewSql, conn))
            {
                cmd.Parameters.AddWithValue("@Id", id.Value);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    var last = r.IsDBNull(1) ? "" : " " + r.GetString(1);
                    Reviews.Add(new ReviewInfo
                    {
                        Customer = r.GetString(0) + last,
                        Rating = Convert.ToInt32(r.GetValue(2)),
                        Comment = r.GetString(3),
                        Date = r.GetDateTime(4)
                    });
                }
            }

            return Page();
        }

        // ---------------------------------------------------------------
        // Add to cart: stores the chosen variant in the session cart that
        // Checkout.cshtml.cs reads (same key + same JSON shape).
        // ---------------------------------------------------------------
        public IActionResult OnPostAddToCart(int? id, string? selectedSku, int quantity)
        {
            if (HttpContext.Session.GetInt32("AccountID") == null)
            {
                TempData["ErrorMessage"] = "Please log in to add items to your cart.";
                return RedirectToPage("/Login", new { itemId = id });
            }

            if (id == null) return RedirectToPage("/Customer/Catalog");

            if (string.IsNullOrWhiteSpace(selectedSku))
            {
                TempData["ErrorMessage"] = "That size/color combination isn't available.";
                return RedirectToPage(new { id });
            }

            if (quantity < 1)
            {
                TempData["ErrorMessage"] = "Quantity must be at least 1.";
                return RedirectToPage(new { id });
            }

            CheckoutModel.CartItemViewModel? newItem = null;
            int totalStock = 0;

            using (var conn = new SqlConnection(_config.GetConnectionString("VogueGridDB")))
            {
                conn.Open();

                // Look the variant up in the DB (don't trust price/name from the browser)
                const string variantSql = @"
                    SELECT pv.SKU, ci.Item_Name, pv.Color, pv.Item_Size, ci.Base_Price
                    FROM Product_Variant pv
                    JOIN Clothing_Item ci ON ci.Item_ID = pv.Item_ID
                    WHERE pv.SKU = @Sku AND pv.Item_ID = @Id;";

                using (var cmd = new SqlCommand(variantSql, conn))
                {
                    cmd.Parameters.AddWithValue("@Sku", selectedSku);
                    cmd.Parameters.AddWithValue("@Id", id.Value);
                    using var r = cmd.ExecuteReader();
                    if (r.Read())
                    {
                        newItem = new CheckoutModel.CartItemViewModel
                        {
                            SKU = r.GetString(0),
                            ItemName = r.GetString(1),
                            Color = r.GetString(2),
                            Size = r.GetString(3),
                            UnitPrice = r.GetDecimal(4),
                            Quantity = 0
                        };
                    }
                }

                if (newItem != null)
                {
                    const string stockSql =
                        "SELECT ISNULL(SUM(Quantity_In_Stock), 0) FROM Stocks WHERE SKU = @Sku;";
                    using var cmd = new SqlCommand(stockSql, conn);
                    cmd.Parameters.AddWithValue("@Sku", selectedSku);
                    totalStock = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }

            if (newItem == null)
            {
                TempData["ErrorMessage"] = "That product variant was not found.";
                return RedirectToPage(new { id });
            }

            // Load the existing cart from the session
            var json = HttpContext.Session.GetString(CartSessionKey);
            var cart = string.IsNullOrEmpty(json)
                ? new List<CheckoutModel.CartItemViewModel>()
                : JsonSerializer.Deserialize<List<CheckoutModel.CartItemViewModel>>(json)
                  ?? new List<CheckoutModel.CartItemViewModel>();

            var existing = cart.FirstOrDefault(i => i.SKU == newItem.SKU);
            int alreadyInCart = existing?.Quantity ?? 0;

            if (alreadyInCart + quantity > totalStock)
            {
                TempData["ErrorMessage"] = totalStock == 0
                    ? "Sorry, this variant is out of stock."
                    : $"Only {totalStock} unit(s) in stock ({alreadyInCart} already in your cart).";
                return RedirectToPage(new { id });
            }

            if (existing != null)
            {
                existing.Quantity += quantity;
            }
            else
            {
                newItem.Quantity = quantity;
                cart.Add(newItem);
            }

            HttpContext.Session.SetString(CartSessionKey, JsonSerializer.Serialize(cart));

            TempData["SuccessMessage"] =
                $"{newItem.ItemName} ({newItem.Size}, {newItem.Color}) × {quantity} added to your cart.";
            return RedirectToPage("/Customer/Checkout");
        }

        // ---------------------------------------------------------------
        // Submit a customer review for the current item
        // ---------------------------------------------------------------
        public IActionResult OnPostSubmitReview(int? id, int? rating, string? comment)
        {
            int? accountId = HttpContext.Session.GetInt32("AccountID");
            if (accountId == null)
            {
                TempData["ErrorMessage"] = "Please log in to submit a review.";
                return RedirectToPage("/Login", new { itemId = id });
            }

            if (id == null) return RedirectToPage("/Customer/Catalog");

            if (rating == null || rating < 1 || rating > 5)
            {
                TempData["ErrorMessage"] = "Please select a rating between 1 and 5.";
                return RedirectToPage(new { id });
            }

            if (string.IsNullOrWhiteSpace(comment))
            {
                TempData["ErrorMessage"] = "Please enter a review comment.";
                return RedirectToPage(new { id });
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("VogueGridDB"));
                conn.Open();

                bool hasReviewId = false;
                bool isIdentity = false;
                using (var checkCmd = new SqlCommand(@"
                    SELECT
                        CASE WHEN COL_LENGTH('Review', 'Review_ID') IS NOT NULL THEN 1 ELSE 0 END,
                        ISNULL(COLUMNPROPERTY(OBJECT_ID('Review'), 'Review_ID', 'IsIdentity'), 0);", conn))
                using (var r = checkCmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        hasReviewId = r.GetInt32(0) == 1;
                        isIdentity = r.GetInt32(1) == 1;
                    }
                }

                if (hasReviewId && !isIdentity)
                {
                    int nextReviewId;
                    using (var maxCmd = new SqlCommand("SELECT ISNULL(MAX(Review_ID), 0) + 1 FROM Review;", conn))
                    {
                        nextReviewId = Convert.ToInt32(maxCmd.ExecuteScalar());
                    }

                    const string insertWithIdSql = @"
                        INSERT INTO Review (Review_ID, Customer_ID, Item_ID, Rating_Stars, Comment_Text, Review_Date)
                        VALUES (@ReviewId, @CustomerId, @ItemId, @Rating, @Comment, GETDATE());";

                    using var cmd = new SqlCommand(insertWithIdSql, conn);
                    cmd.Parameters.AddWithValue("@ReviewId", nextReviewId);
                    cmd.Parameters.AddWithValue("@CustomerId", accountId.Value);
                    cmd.Parameters.AddWithValue("@ItemId", id.Value);
                    cmd.Parameters.AddWithValue("@Rating", rating.Value);
                    cmd.Parameters.AddWithValue("@Comment", comment.Trim());
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    const string insertSql = @"
                        INSERT INTO Review (Customer_ID, Item_ID, Rating_Stars, Comment_Text, Review_Date)
                        VALUES (@CustomerId, @ItemId, @Rating, @Comment, GETDATE());";

                    using var cmd = new SqlCommand(insertSql, conn);
                    cmd.Parameters.AddWithValue("@CustomerId", accountId.Value);
                    cmd.Parameters.AddWithValue("@ItemId", id.Value);
                    cmd.Parameters.AddWithValue("@Rating", rating.Value);
                    cmd.Parameters.AddWithValue("@Comment", comment.Trim());
                    cmd.ExecuteNonQuery();
                }

                TempData["SuccessMessage"] = "Thank you! Your review has been submitted.";
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = $"Could not submit review: {ex.Message}";
            }

            return RedirectToPage(new { id });
        }
    }

    public class ItemInfo
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public string Gender { get; set; } = "";
        public decimal BasePrice { get; set; }
        public string Supplier { get; set; } = "";

        public string PriceText => "E£ " + BasePrice.ToString("F2", CultureInfo.InvariantCulture);
        public string GenderLabel =>
            CatalogModel.GenderCodes.FirstOrDefault(g => g.Value == Gender).Key ?? Gender;
    }

    public class VariantInfo
    {
        public string Sku { get; set; } = "";
        public string Size { get; set; } = "";
        public string Color { get; set; } = "";
        public int Units { get; set; }
        public List<string> Branches { get; set; } = new();

        public string Availability => Units == 0 ? "Out of stock" : string.Join(" | ", Branches);
    }

    public class ReviewInfo
    {
        public string Customer { get; set; } = "";
        public int Rating { get; set; }
        public string Comment { get; set; } = "";
        public DateTime Date { get; set; }
    }
}