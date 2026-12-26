using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Admin
{
    public class ManageUsersModel : PageModel
    {
        private readonly string _connectionString;

        public ManageUsersModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        }

        public string AdminEmail { get; set; } = string.Empty;

        [TempData] public string? SuccessMessage { get; set; }
        [TempData] public string? ErrorMessage { get; set; }

        [BindProperty(SupportsGet = true)] public string RoleFilter { get; set; } = "All";
        [BindProperty(SupportsGet = true)] public string? SearchTerm { get; set; }

        public List<UserRow> Users { get; set; } = new();
        public List<BranchOption> Branches { get; set; } = new();

        public int TotalCount { get; set; }
        public int AdminCount { get; set; }
        public int AssociateCount { get; set; }
        public int CustomerCount { get; set; }

        // Create User Form Model
        [BindProperty] public CreateUserInput NewUser { get; set; } = new();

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
                LoadBranches(conn);
                LoadCounts(conn);
                LoadUsers(conn);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Database error while loading users: {ex.Message}";
            }

            return Page();
        }

        public IActionResult OnPostCreateUser()
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            if (string.IsNullOrWhiteSpace(NewUser.Username) ||
                string.IsNullOrWhiteSpace(NewUser.Email) ||
                string.IsNullOrWhiteSpace(NewUser.Password) ||
                string.IsNullOrWhiteSpace(NewUser.FirstName) ||
                string.IsNullOrWhiteSpace(NewUser.PhoneNumber))
            {
                ErrorMessage = "Username, Email, Password, First Name, and Phone Number are required.";
                return RedirectToPage(new { RoleFilter, SearchTerm });
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var tx = conn.BeginTransaction();

                // Compute next Account_ID since Account_ID is INT PRIMARY KEY (non-IDENTITY)
                int nextId;
                using (var idCmd = new SqlCommand("SELECT ISNULL(MAX(Account_ID), 0) + 1 FROM Account;", conn, tx))
                {
                    nextId = Convert.ToInt32(idCmd.ExecuteScalar());
                }

                const string insertAccount = @"
                    INSERT INTO Account (Account_ID, Username, Email, Password_Hash, Phone_Number, First_Name, Last_Name)
                    VALUES (@AccountID, @Username, @Email, @PasswordHash, @PhoneNumber, @FirstName, @LastName);";

                using (var cmd = new SqlCommand(insertAccount, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@AccountID", nextId);
                    cmd.Parameters.AddWithValue("@Username", NewUser.Username.Trim());
                    cmd.Parameters.AddWithValue("@Email", NewUser.Email.Trim().ToLower());
                    cmd.Parameters.AddWithValue("@PasswordHash", NewUser.Password.Trim());
                    cmd.Parameters.AddWithValue("@PhoneNumber", NewUser.PhoneNumber.Trim());
                    cmd.Parameters.AddWithValue("@FirstName", NewUser.FirstName.Trim());
                    cmd.Parameters.AddWithValue("@LastName", string.IsNullOrWhiteSpace(NewUser.LastName) ? DBNull.Value : NewUser.LastName.Trim());
                    cmd.ExecuteNonQuery();
                }

                if (NewUser.RoleType == "Admin")
                {
                    const string sql = "INSERT INTO Administrator (Account_ID, Admin_Role) VALUES (@AccountID, @AdminRole);";
                    using var cmd = new SqlCommand(sql, conn, tx);
                    cmd.Parameters.AddWithValue("@AccountID", nextId);
                    cmd.Parameters.AddWithValue("@AdminRole", string.IsNullOrWhiteSpace(NewUser.AdminRole) ? "System Admin" : NewUser.AdminRole.Trim());
                    cmd.ExecuteNonQuery();
                }
                else if (NewUser.RoleType == "Associate")
                {
                    if (!NewUser.BranchId.HasValue)
                    {
                        tx.Rollback();
                        ErrorMessage = "Please select a Store Branch for the new Sales Associate.";
                        return RedirectToPage(new { RoleFilter, SearchTerm });
                    }

                    int nextEmpCode;
                    using (var empCmd = new SqlCommand("SELECT ISNULL(MAX(Employee_Code), 100) + 1 FROM Sales_Associate;", conn, tx))
                    {
                        nextEmpCode = Convert.ToInt32(empCmd.ExecuteScalar());
                    }

                    const string sql = @"
        INSERT INTO Sales_Associate (Account_ID, Employee_Code, Hire_Date, Branch_ID)
        VALUES (@AccountID, @EmployeeCode, GETDATE(), @BranchID);";

                    using var cmd = new SqlCommand(sql, conn, tx);
                    cmd.Parameters.AddWithValue("@AccountID", nextId);
                    cmd.Parameters.AddWithValue("@EmployeeCode", nextEmpCode);
                    cmd.Parameters.AddWithValue("@BranchID", NewUser.BranchId.Value);
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    const string sql = @"
                        INSERT INTO Customer (Account_ID, Preferred_Size, Address_City, Address_Street, Building_No)
                        VALUES (@AccountID, @PreferredSize, @City, @Street, @BuildingNo);";
                    using var cmd = new SqlCommand(sql, conn, tx);
                    cmd.Parameters.AddWithValue("@AccountID", nextId);
                    cmd.Parameters.AddWithValue("@PreferredSize", string.IsNullOrWhiteSpace(NewUser.PreferredSize) ? "M" : NewUser.PreferredSize.Trim());
                    cmd.Parameters.AddWithValue("@City", string.IsNullOrWhiteSpace(NewUser.AddressCity) ? "Cairo" : NewUser.AddressCity.Trim());
                    cmd.Parameters.AddWithValue("@Street", string.IsNullOrWhiteSpace(NewUser.AddressStreet) ? "Main St" : NewUser.AddressStreet.Trim());
                    cmd.Parameters.AddWithValue("@BuildingNo", string.IsNullOrWhiteSpace(NewUser.BuildingNo) ? "1" : NewUser.BuildingNo.Trim());
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
                SuccessMessage = $"Created {NewUser.RoleType} account #{nextId} ({NewUser.Email.Trim().ToLower()}).";
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ErrorMessage = $"Duplicate value error: {ex.Message}";
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                ErrorMessage = $"Constraint validation failed (check email format like user@domain.com): {ex.Message}";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Failed to create user: {ex.Message}";
            }

            return RedirectToPage(new { RoleFilter, SearchTerm });
        }

        public IActionResult OnPostUpdateBranch(int accountId, int branchId)
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                const string sql = "UPDATE Sales_Associate SET Branch_ID = @BranchID WHERE Account_ID = @AccountID;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@BranchID", branchId);
                cmd.Parameters.AddWithValue("@AccountID", accountId);
                cmd.ExecuteNonQuery();
                SuccessMessage = $"Updated branch assignment for Sales Associate #{accountId}.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Could not update branch: {ex.Message}";
            }

            return RedirectToPage(new { RoleFilter, SearchTerm });
        }

        public IActionResult OnPostUpdateAdminRole(int accountId, string adminRole)
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            if (string.IsNullOrWhiteSpace(adminRole))
            {
                ErrorMessage = "Admin Role cannot be empty.";
                return RedirectToPage(new { RoleFilter, SearchTerm });
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                const string sql = "UPDATE Administrator SET Admin_Role = @AdminRole WHERE Account_ID = @AccountID;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@AdminRole", adminRole.Trim());
                cmd.Parameters.AddWithValue("@AccountID", accountId);
                cmd.ExecuteNonQuery();
                SuccessMessage = $"Updated role for Administrator #{accountId}.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Could not update admin role: {ex.Message}";
            }

            return RedirectToPage(new { RoleFilter, SearchTerm });
        }

        public IActionResult OnPostDeleteUser(int accountId, string roleType)
        {
            if (!IsAdmin()) return RedirectToPage("/Index");

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var tx = conn.BeginTransaction();

                if (roleType == "Associate")
                {
                    using (var cmdOrders = new SqlCommand(
                        "UPDATE Customer_Order SET Sales_Associate_ID = NULL WHERE Sales_Associate_ID = @AccountID;", conn, tx))
                    {
                        cmdOrders.Parameters.AddWithValue("@AccountID", accountId);
                        cmdOrders.ExecuteNonQuery();
                    }

                    using (var cmdReturns = new SqlCommand(
                        "UPDATE Return_Exchange SET Handled_By = NULL WHERE Handled_By = @AccountID;", conn, tx))
                    {
                        cmdReturns.Parameters.AddWithValue("@AccountID", accountId);
                        cmdReturns.ExecuteNonQuery();
                    }
                }

                string childDelete = roleType switch
                {
                    "Admin" => "DELETE FROM Administrator WHERE Account_ID = @AccountID;",
                    "Associate" => "DELETE FROM Sales_Associate WHERE Account_ID = @AccountID;",
                    "Customer" => "DELETE FROM Customer WHERE Account_ID = @AccountID;",
                    _ => string.Empty
                };

                if (!string.IsNullOrEmpty(childDelete))
                {
                    using var childCmd = new SqlCommand(childDelete, conn, tx);
                    childCmd.Parameters.AddWithValue("@AccountID", accountId);
                    childCmd.ExecuteNonQuery();
                }

                using (var accCmd = new SqlCommand("DELETE FROM Account WHERE Account_ID = @AccountID;", conn, tx))
                {
                    accCmd.Parameters.AddWithValue("@AccountID", accountId);
                    accCmd.ExecuteNonQuery();
                }

                tx.Commit();
                SuccessMessage = $"Deleted account #{accountId}.";
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                ErrorMessage = $"Cannot delete account #{accountId} because it is referenced by existing orders, returns, or reviews.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Delete failed: {ex.Message}";
            }

            return RedirectToPage(new { RoleFilter, SearchTerm });
        }
        private bool IsAdmin() =>
            string.Equals(HttpContext.Session.GetString("UserRole"), "Admin", StringComparison.OrdinalIgnoreCase);

        private void LoadBranches(SqlConnection conn)
        {
            using var cmd = new SqlCommand("SELECT Branch_ID, Branch_Name FROM Store_Branch ORDER BY Branch_Name;", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                Branches.Add(new BranchOption { BranchId = r.GetInt32(0), BranchName = r.GetString(1) });
            }
        }

        private void LoadCounts(SqlConnection conn)
        {
            const string sql = @"
                SELECT
                    (SELECT COUNT(*) FROM Account),
                    (SELECT COUNT(*) FROM Administrator),
                    (SELECT COUNT(*) FROM Sales_Associate),
                    (SELECT COUNT(*) FROM Customer);";
            using var cmd = new SqlCommand(sql, conn);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                TotalCount = r.GetInt32(0);
                AdminCount = r.GetInt32(1);
                AssociateCount = r.GetInt32(2);
                CustomerCount = r.GetInt32(3);
            }
        }

        private void LoadUsers(SqlConnection conn)
        {
            const string sql = @"
                SELECT
                    A.Account_ID,
                    A.Username,
                    A.Email,
                    A.Phone_Number,
                    A.First_Name,
                    ISNULL(A.Last_Name, '') AS Last_Name,
                    CASE
                        WHEN AD.Account_ID IS NOT NULL THEN 'Admin'
                        WHEN SA.Account_ID IS NOT NULL THEN 'Associate'
                        WHEN C.Account_ID IS NOT NULL THEN 'Customer'
                        ELSE 'Unassigned'
                    END AS Role_Type,
                    AD.Admin_Role,
                    SA.Branch_ID,
                    SB.Branch_Name,
                    C.Preferred_Size,
                    C.Address_City
                FROM Account A
                LEFT JOIN Administrator AD ON A.Account_ID = AD.Account_ID
                LEFT JOIN Sales_Associate SA ON A.Account_ID = SA.Account_ID
                LEFT JOIN Store_Branch SB ON SA.Branch_ID = SB.Branch_ID
                LEFT JOIN Customer C ON A.Account_ID = C.Account_ID
                WHERE (@Search IS NULL
                       OR A.Username LIKE '%' + @Search + '%'
                       OR A.Email LIKE '%' + @Search + '%'
                       OR A.First_Name LIKE '%' + @Search + '%'
                       OR A.Last_Name LIKE '%' + @Search + '%')
                ORDER BY A.Account_ID;";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Search", string.IsNullOrWhiteSpace(SearchTerm) ? DBNull.Value : SearchTerm.Trim());

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var roleType = r.GetString(6);
                if (!string.Equals(RoleFilter, "All", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(RoleFilter, roleType, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Users.Add(new UserRow
                {
                    AccountId = r.GetInt32(0),
                    Username = r.GetString(1),
                    Email = r.GetString(2),
                    PhoneNumber = r.GetString(3),
                    FullName = $"{r.GetString(4)} {r.GetString(5)}".Trim(),
                    RoleType = roleType,
                    AdminRole = r.IsDBNull(7) ? null : r.GetString(7),
                    BranchId = r.IsDBNull(8) ? null : r.GetInt32(8),
                    BranchName = r.IsDBNull(9) ? null : r.GetString(9),
                    PreferredSize = r.IsDBNull(10) ? null : r.GetString(10),
                    AddressCity = r.IsDBNull(11) ? null : r.GetString(11)
                });
            }
        }

        public class BranchOption
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; } = string.Empty;
        }

        public class UserRow
        {
            public int AccountId { get; set; }
            public string Username { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string PhoneNumber { get; set; } = string.Empty;
            public string FullName { get; set; } = string.Empty;
            public string RoleType { get; set; } = string.Empty;
            public string? AdminRole { get; set; }
            public int? BranchId { get; set; }
            public string? BranchName { get; set; }
            public string? PreferredSize { get; set; }
            public string? AddressCity { get; set; }
        }

        public class CreateUserInput
        {
            public string RoleType { get; set; } = "Associate";
            public string Username { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string PhoneNumber { get; set; } = string.Empty;
            public string FirstName { get; set; } = string.Empty;
            public string? LastName { get; set; }
            public string? AdminRole { get; set; }
            public int? BranchId { get; set; }
            public string? PreferredSize { get; set; } = "M";
            public string? AddressCity { get; set; }
            public string? AddressStreet { get; set; }
            public string? BuildingNo { get; set; }
        }
    }
}
