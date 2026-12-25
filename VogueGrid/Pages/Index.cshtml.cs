using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace VogueGrid.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _config;

        public IndexModel(IConfiguration config)
        {
            _config = config;
        }

        public List<LandingItem> Items { get; } = new();
        public List<string> Categories { get; private set; } = new();

        public static readonly Dictionary<string, string> GenderLabels = new()
        {
            ["U"] = "Unisex",
            ["M"] = "Men",
            ["F"] = "Women"
        };

        public void OnGet()
        {
            const string sql = @"
                SELECT ci.Item_ID, ci.Item_Name, ci.Category, ci.Base_Price, ci.Gender
                FROM Clothing_Item ci
                ORDER BY ci.Item_ID;";

            var connStr = _config.GetConnectionString("VogueGridDB")
                          ?? _config.GetConnectionString("DefaultConnection");

            using var conn = new SqlConnection(connStr);
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Items.Add(new LandingItem
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Category = reader.GetString(2),
                    BasePrice = reader.GetDecimal(3),
                    Gender = reader.GetString(4)
                });
            }

            Categories = Items
                .Select(i => i.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToList();
        }
    }

    public class LandingItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal BasePrice { get; set; }
        public string Gender { get; set; } = "";

        public string PriceText => "E£ " + BasePrice.ToString("F2", CultureInfo.InvariantCulture);

        public string GenderLabel =>
            IndexModel.GenderLabels.TryGetValue(Gender, out var label) ? label : Gender;
    }
}