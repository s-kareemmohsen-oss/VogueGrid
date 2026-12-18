using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace VogueGrid.Pages.Customer
{
    public class CatalogModel : PageModel
    {
        private readonly IConfiguration _config;

        public CatalogModel(IConfiguration config)
        {
            _config = config;
        }

        // Filled automatically from the filter form (?category=Tops&gender=Men ...)
        [BindProperty(SupportsGet = true)] public string? Category { get; set; }
        [BindProperty(SupportsGet = true)] public string? Gender { get; set; }
        [BindProperty(SupportsGet = true)] public string? Size { get; set; }
        [BindProperty(SupportsGet = true)] public string? Color { get; set; }
        [BindProperty(SupportsGet = true)] public string? PriceRange { get; set; }

        public List<CatalogItem> Items { get; } = new();

        // Dropdown text -> letter stored in Clothing_Item.Gender (ASSUMED, please confirm)
        public static readonly Dictionary<string, string> GenderCodes = new()
        {
            ["Unisex"] = "U",
            ["Men"] = "M",
            ["Women"] = "F"
        };

        public void OnGet()
        {
            // Read "0 – 100" and pull out the two numbers
            decimal? minPrice = null, maxPrice = null;
            var numbers = Regex.Matches(PriceRange ?? "", @"\d+(\.\d+)?");
            if (numbers.Count >= 2)
            {
                minPrice = decimal.Parse(numbers[0].Value, CultureInfo.InvariantCulture);
                maxPrice = decimal.Parse(numbers[1].Value, CultureInfo.InvariantCulture);
            }

            string? genderCode = null;
            if (Gender != null && GenderCodes.TryGetValue(Gender, out var code))
                genderCode = code;

            // An empty filter (@x IS NULL) means "don't filter on this"
            const string sql = @"
                SELECT ci.Item_ID, ci.Item_Name, ci.Category, ci.Base_Price, ci.Gender
                FROM Clothing_Item ci
                WHERE (@Category IS NULL OR ci.Category = @Category)
                  AND (@Gender   IS NULL OR ci.Gender = @Gender)
                  AND (@MinPrice IS NULL OR ci.Base_Price >= @MinPrice)
                  AND (@MaxPrice IS NULL OR ci.Base_Price <= @MaxPrice)
                  AND (@Size  IS NULL OR EXISTS (SELECT 1 FROM Product_Variant v
                                                 WHERE v.Item_ID = ci.Item_ID AND v.Item_Size = @Size))
                  AND (@Color IS NULL OR EXISTS (SELECT 1 FROM Product_Variant v
                                                 WHERE v.Item_ID = ci.Item_ID AND v.Color = @Color))
                ORDER BY ci.Item_ID;";

            var connStr = _config.GetConnectionString("VogueGridDB");

            using var conn = new SqlConnection(connStr);
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@Category", ToDb(Category));
            cmd.Parameters.AddWithValue("@Gender", ToDb(genderCode));
            cmd.Parameters.AddWithValue("@Size", ToDb(Size));
            cmd.Parameters.AddWithValue("@Color", ToDb(Color));
            cmd.Parameters.AddWithValue("@MinPrice", (object?)minPrice ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MaxPrice", (object?)maxPrice ?? DBNull.Value);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Items.Add(new CatalogItem
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Category = reader.GetString(2),
                    BasePrice = reader.GetDecimal(3),
                    Gender = reader.GetString(4)
                });
            }
        }

        private static object ToDb(string? value) =>
            string.IsNullOrWhiteSpace(value) ? DBNull.Value : value;
    }

    public class CatalogItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal BasePrice { get; set; }
        public string Gender { get; set; } = "";

        public string PriceText => "E£" + BasePrice.ToString("F2", CultureInfo.InvariantCulture);

        public string GenderLabel =>
            CatalogModel.GenderCodes.FirstOrDefault(g => g.Value == Gender).Key ?? Gender;
    }
}