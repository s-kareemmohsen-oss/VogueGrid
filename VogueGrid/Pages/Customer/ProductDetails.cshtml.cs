using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace VogueGrid.Pages.Customer
{
    public class ProductDetailsModel : PageModel
    {
        private readonly IConfiguration _config;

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