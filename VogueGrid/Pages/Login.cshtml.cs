using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace VogueGrid.Pages
{
    public class LoginModel : PageModel
    {
        private readonly IConfiguration _config;

        public LoginModel(IConfiguration config)
        {
            _config = config;
        }

        [BindProperty(SupportsGet = true)]
        public bool ShowRegister { get; set; } = false;

        [BindProperty(SupportsGet = true)]
        public int? ItemId { get; set; }

        // L input
        [BindProperty] public string LoginEmail { get; set; } = string.Empty;
        [BindProperty] public string LoginPassword { get; set; } = string.Empty;

        // r input
        [BindProperty] public string FirstName { get; set; } = string.Empty;
        [BindProperty] public string LastName { get; set; } = string.Empty;
        [BindProperty] public string Username { get; set; } = string.Empty;
        [BindProperty] public string Email { get; set; } = string.Empty;
        [BindProperty] public string PhoneNumber { get; set; } = string.Empty;
        [BindProperty] public string Password { get; set; } = string.Empty;
        [BindProperty] public string PreferredSize { get; set; } = "M";
        [BindProperty] public string AddressCity { get; set; } = string.Empty;
        [BindProperty] public string AddressStreet { get; set; } = string.Empty;
        [BindProperty] public string BuildingNo { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }

        public void OnGet() { }

        public IActionResult OnPostLogin()
        {
            string connStr = _config.GetConnectionString("DefaultConnection")!;
            string loginInput = LoginEmail.Trim();

            using SqlConnection conn = new(connStr);
            conn.Open();

            // Based on C01-1
            string sql = @"
                SELECT 
                    A.Account_ID,
                    A.Username,
                    A.Email,
                    A.First_Name,
                    A.Last_Name,
                    C.Preferred_Size,
                    SA.Branch_ID,
                    CASE 
                        WHEN ADM.Account_ID IS NOT NULL THEN 'Admin'
                        WHEN SA.Account_ID IS NOT NULL THEN 'Associate'
                        WHEN C.Account_ID IS NOT NULL THEN 'Customer'
                        ELSE 'Unknown'
                    END AS RoleName
                FROM Account A
                LEFT JOIN Customer C ON A.Account_ID = C.Account_ID
                LEFT JOIN Sales_Associate SA ON A.Account_ID = SA.Account_ID
                LEFT JOIN Administrator ADM ON A.Account_ID = ADM.Account_ID
                WHERE (A.Username = @LoginInput OR A.Email = @LoginInput)
                  AND A.Password_Hash = @PasswordHash;";

            using SqlCommand cmd = new(sql, conn);
            cmd.Parameters.AddWithValue("@LoginInput", loginInput);
            cmd.Parameters.AddWithValue("@PasswordHash", LoginPassword);

            using SqlDataReader reader = cmd.ExecuteReader();
            if (!reader.Read())
            {
                ErrorMessage = "Invalid email/username or password.";
                return Page();
            }

            int accountId = reader.GetInt32(0);
            string username = reader.GetString(1);
            string role = reader.GetString(7);
            int branchId = reader.IsDBNull(6) ? 0 : reader.GetInt32(6);

            HttpContext.Session.SetInt32("AccountID", accountId);
            HttpContext.Session.SetString("UserName", username);
            HttpContext.Session.SetString("UserRole", role);

            if (role == "Admin")
            {
                return RedirectToPage("/Admin/Dashboard");
            }
            else if (role == "Associate")
            {
                HttpContext.Session.SetInt32("BranchID", branchId);
                return RedirectToPage("/Associate/OrdersPOS");
            }
            else if (role == "Customer")
            {
                return ItemId.HasValue
                    ? RedirectToPage("/Customer/ProductDetails", new { id = ItemId.Value })
                    : RedirectToPage("/Customer/Catalog");
            }

            ErrorMessage = "Account has no assigned role.";
            return Page();
        }

        public IActionResult OnPostRegister()
        {
            string connStr = _config.GetConnectionString("DefaultConnection")!;

            using SqlConnection conn = new(connStr);
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction();

            try
            {
                int nextAccountId;
                using (SqlCommand cmdMax = new("SELECT ISNULL(MAX(Account_ID), 0) + 1 FROM Account;", conn, tx))
                {
                    nextAccountId = (int)cmdMax.ExecuteScalar()!;
                }

                // exact C01-2 
                string insertAccountSql = @"
                    INSERT INTO Account (Account_ID, Username, Email, Password_Hash, Phone_Number, First_Name, Last_Name)
                    VALUES (@AccountID, @Username, @Email, @PasswordHash, @PhoneNumber, @FirstName, @LastName);";

                using (SqlCommand cmdAcc = new(insertAccountSql, conn, tx))
                {
                    cmdAcc.Parameters.AddWithValue("@AccountID", nextAccountId);
                    cmdAcc.Parameters.AddWithValue("@Username", Username.Trim());
                    cmdAcc.Parameters.AddWithValue("@Email", Email.Trim());
                    cmdAcc.Parameters.AddWithValue("@PasswordHash", Password);
                    cmdAcc.Parameters.AddWithValue("@PhoneNumber", PhoneNumber.Trim());
                    cmdAcc.Parameters.AddWithValue("@FirstName", FirstName.Trim());
                    cmdAcc.Parameters.AddWithValue("@LastName", string.IsNullOrWhiteSpace(LastName) ? DBNull.Value : LastName.Trim());
                    cmdAcc.ExecuteNonQuery();
                }

                // exact C01-2 
                string insertCustomerSql = @"
                    INSERT INTO Customer (Account_ID, Preferred_Size, Address_City, Address_Street, Building_No)
                    VALUES (@AccountID, @PreferredSize, @City, @Street, @BuildingNo);";

                using (SqlCommand cmdCust = new(insertCustomerSql, conn, tx))
                {
                    cmdCust.Parameters.AddWithValue("@AccountID", nextAccountId);
                    cmdCust.Parameters.AddWithValue("@PreferredSize", string.IsNullOrWhiteSpace(PreferredSize) ? DBNull.Value : PreferredSize);
                    cmdCust.Parameters.AddWithValue("@City", string.IsNullOrWhiteSpace(AddressCity) ? DBNull.Value : AddressCity.Trim());
                    cmdCust.Parameters.AddWithValue("@Street", string.IsNullOrWhiteSpace(AddressStreet) ? DBNull.Value : AddressStreet.Trim());
                    cmdCust.Parameters.AddWithValue("@BuildingNo", string.IsNullOrWhiteSpace(BuildingNo) ? DBNull.Value : BuildingNo.Trim());
                    cmdCust.ExecuteNonQuery();
                }

                tx.Commit();

                HttpContext.Session.SetInt32("AccountID", nextAccountId);
                HttpContext.Session.SetString("UserName", Username.Trim());
                HttpContext.Session.SetString("UserRole", "Customer");

                return ItemId.HasValue
                    ? RedirectToPage("/Customer/ProductDetails", new { id = ItemId.Value })
                    : RedirectToPage("/Customer/Catalog");
            }
            catch (SqlException ex)
            {
                tx.Rollback();
                ShowRegister = true;
                ErrorMessage = $"Registration failed: {ex.Message}";
                return Page();
            }
        }

        public IActionResult OnGetLogout()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }
    }
}