using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Admin
{
    public class DashboardModel : PageModel
    {
        private readonly string _connectionString;

        public DashboardModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        }

        // Logged-in Admin display
        public string AdminEmail { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }

        // KPI Summary (from ahmed.sql Query 1)
        public DashboardKpi Kpi { get; set; } = new();

        // Branch Overview (from ahmed.sql Query 2)
        public List<BranchSummaryRow> BranchSummaries { get; set; } = new();

        // Dropdowns & Filters (from ahmed.sql Query 3 & 4)
        public List<BranchOption> Branches { get; set; } = new();

        [BindProperty(SupportsGet = true)] public int? BranchId { get; set; }
        [BindProperty(SupportsGet = true)] public string? OrderStatus { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? StartDate { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? EndDate { get; set; }
        [BindProperty(SupportsGet = true)] public int? ViewOrderId { get; set; }

        // Filtered Orders List
        public List<OrderMonitorRow> Orders { get; set; } = new();

        // Selected Order Detail Inspector
        public OrderDetailView? SelectedOrder { get; set; }

        public IActionResult OnGet()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToPage("/Index");
            }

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

                LoadKpis(conn);
                LoadBranchSummaries(conn);
                LoadBranchDropdown(conn);
                LoadFilteredOrders(conn);

                if (ViewOrderId.HasValue)
                {
                    LoadOrderDetails(conn, ViewOrderId.Value);
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Database error while loading dashboard: {ex.Message}";
            }

            return Page();
        }

        private void LoadKpis(SqlConnection conn)
        {
            const string sql = @"
                SELECT
                    (SELECT COUNT(*) FROM Store_Branch) AS Total_Branches,
                    (SELECT COUNT(*) FROM Customer) AS Total_Customers,
                    (SELECT COUNT(*) FROM Sales_Associate) AS Total_Associates,
                    (SELECT COUNT(*) FROM Customer_Order) AS Total_Orders,
                    (SELECT ISNULL(SUM(Total_Amount), 0) FROM Customer_Order) AS Total_Order_Value,
                    (SELECT ISNULL(SUM(P.Amount_Paid), 0)
                     FROM Customer_Order CO
                     JOIN Payment P ON CO.Payment_ID = P.Payment_ID
                     WHERE CO.Order_Status = 'Delivered') AS Recorded_Paid_Amount,
                    (SELECT ISNULL(SUM(CO.Total_Amount), 0)
                     FROM Customer_Order CO
                     WHERE CO.Order_Status IN ('Pending', 'Processing', 'Shipped')) AS Pending_Amount,
                    (SELECT COUNT(*)
                     FROM Return_Exchange
                     WHERE Request_Status NOT IN ('Approved', 'Rejected', 'Completed')) AS Open_Requests,
                    (SELECT COUNT(*) FROM Review) AS Total_Reviews,
                    (SELECT COUNT(*)
                     FROM Stocks
                     WHERE Quantity_In_Stock <= Reorder_Threshold) AS Low_Stock_Records;";

            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                Kpi = new DashboardKpi
                {
                    TotalBranches = reader.GetInt32(0),
                    TotalCustomers = reader.GetInt32(1),
                    TotalAssociates = reader.GetInt32(2),
                    TotalOrders = reader.GetInt32(3),
                    TotalOrderValue = reader.GetDecimal(4),
                    RecordedPaidAmount = reader.GetDecimal(5),
                    PendingAmount = reader.GetDecimal(6),
                    OpenRequests = reader.GetInt32(7),
                    TotalReviews = reader.GetInt32(8),
                    LowStockRecords = reader.GetInt32(9)
                };
            }
        }

        private void LoadBranchSummaries(SqlConnection conn)
        {
            const string sql = @"
                SELECT
                    SB.Branch_ID,
                    SB.Branch_Name,
                    SB.City,
                    (SELECT COUNT(*)
                     FROM Customer_Order CO
                     WHERE CO.Branch_ID = SB.Branch_ID) AS Orders_Count,
                    (SELECT COUNT(*)
                     FROM Return_Exchange RE
                     JOIN Customer_Order CO ON RE.Order_ID = CO.Order_ID
                     WHERE CO.Branch_ID = SB.Branch_ID
                       AND RE.Request_Status NOT IN ('Approved', 'Rejected', 'Completed')) AS Open_Requests_Count,
                    (SELECT COUNT(*)
                     FROM Stocks S
                     WHERE S.Branch_ID = SB.Branch_ID
                       AND S.Quantity_In_Stock <= S.Reorder_Threshold) AS Low_Stock_Variants
                FROM Store_Branch SB
                ORDER BY SB.Branch_ID;";

            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                BranchSummaries.Add(new BranchSummaryRow
                {
                    BranchId = reader.GetInt32(0),
                    BranchName = reader.GetString(1),
                    City = reader.GetString(2),
                    OrdersCount = reader.GetInt32(3),
                    OpenRequestsCount = reader.GetInt32(4),
                    LowStockVariants = reader.GetInt32(5)
                });
            }
        }

        private void LoadBranchDropdown(SqlConnection conn)
        {
            const string sql = "SELECT Branch_ID, Branch_Name FROM Store_Branch ORDER BY Branch_Name;";
            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Branches.Add(new BranchOption
                {
                    BranchId = reader.GetInt32(0),
                    BranchName = reader.GetString(1)
                });
            }
        }

        private void LoadFilteredOrders(SqlConnection conn)
        {
            const string sql = @"
                SELECT
                    CO.Order_ID,
                    CO.Order_Date,
                    A.First_Name,
                    ISNULL(A.Last_Name, '') AS Last_Name,
                    SB.Branch_Name,
                    CO.Order_Type,
                    CO.Order_Status,
                    CO.Total_Amount
                FROM Customer_Order CO
                JOIN Account A ON CO.Customer_ID = A.Account_ID
                JOIN Store_Branch SB ON CO.Branch_ID = SB.Branch_ID
                WHERE (@BranchID IS NULL OR CO.Branch_ID = @BranchID)
                  AND (@OrderStatus IS NULL OR CO.Order_Status = @OrderStatus)
                  AND (@StartDate IS NULL OR CO.Order_Date >= @StartDate)
                  AND (@EndDate IS NULL OR CO.Order_Date < DATEADD(DAY, 1, @EndDate))
                ORDER BY CO.Order_Date DESC;";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BranchID", (object?)BranchId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@OrderStatus", string.IsNullOrWhiteSpace(OrderStatus) ? DBNull.Value : OrderStatus);
            cmd.Parameters.AddWithValue("@StartDate", (object?)StartDate ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@EndDate", (object?)EndDate ?? DBNull.Value);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Orders.Add(new OrderMonitorRow
                {
                    OrderId = reader.GetInt32(0),
                    OrderDate = reader.GetDateTime(1),
                    CustomerName = $"{reader.GetString(2)} {reader.GetString(3)}".Trim(),
                    BranchName = reader.GetString(4),
                    OrderType = reader.GetString(5),
                    OrderStatus = reader.GetString(6),
                    TotalAmount = reader.GetDecimal(7)
                });
            }
        }

        private void LoadOrderDetails(SqlConnection conn, int orderId)
        {
            const string headerSql = @"
                SELECT
                    CO.Order_ID, CO.Order_Date, CO.Order_Type, CO.Order_Status, CO.Total_Amount,
                    A.First_Name, ISNULL(A.Last_Name, ''), A.Email, A.Phone_Number,
                    SB.Branch_Name, P.Payment_Method, P.Amount_Paid
                FROM Customer_Order CO
                JOIN Account A ON CO.Customer_ID = A.Account_ID
                JOIN Store_Branch SB ON CO.Branch_ID = SB.Branch_ID
                JOIN Payment P ON CO.Payment_ID = P.Payment_ID
                WHERE CO.Order_ID = @OrderID;";

            using (var cmd = new SqlCommand(headerSql, conn))
            {
                cmd.Parameters.AddWithValue("@OrderID", orderId);
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    SelectedOrder = new OrderDetailView
                    {
                        OrderId = reader.GetInt32(0),
                        OrderDate = reader.GetDateTime(1),
                        OrderType = reader.GetString(2),
                        OrderStatus = reader.GetString(3),
                        TotalAmount = reader.GetDecimal(4),
                        CustomerName = $"{reader.GetString(5)} {reader.GetString(6)}".Trim(),
                        CustomerEmail = reader.GetString(7),
                        CustomerPhone = reader.GetString(8),
                        BranchName = reader.GetString(9),
                        PaymentMethod = reader.GetString(10),
                        AmountPaid = reader.GetDecimal(11)
                    };
                }
            }

            if (SelectedOrder == null) return;

            const string itemsSql = @"
                SELECT
                    OI.SKU, CI.Item_Name, PV.Color, PV.Item_Size,
                    OI.Quantity, OI.Unit_Price, (OI.Quantity * OI.Unit_Price) AS Line_Total
                FROM Order_Item OI
                JOIN Product_Variant PV ON OI.SKU = PV.SKU
                JOIN Clothing_Item CI ON PV.Item_ID = CI.Item_ID
                WHERE OI.Order_ID = @OrderID;";

            using var itemCmd = new SqlCommand(itemsSql, conn);
            itemCmd.Parameters.AddWithValue("@OrderID", orderId);
            using var itemReader = itemCmd.ExecuteReader();
            while (itemReader.Read())
            {
                SelectedOrder.Items.Add(new OrderLineItemRow
                {
                    Sku = itemReader.GetString(0),
                    ItemName = itemReader.GetString(1),
                    Color = itemReader.GetString(2),
                    Size = itemReader.GetString(3),
                    Quantity = itemReader.GetInt32(4),
                    UnitPrice = itemReader.GetDecimal(5),
                    LineTotal = itemReader.GetDecimal(6)
                });
            }
        }

        public class DashboardKpi
        {
            public int TotalBranches { get; set; }
            public int TotalCustomers { get; set; }
            public int TotalAssociates { get; set; }
            public int TotalOrders { get; set; }
            public decimal TotalOrderValue { get; set; }
            public decimal RecordedPaidAmount { get; set; }
            public decimal PendingAmount { get; set; }
            public int OpenRequests { get; set; }
            public int TotalReviews { get; set; }
            public int LowStockRecords { get; set; }
        }

        public class BranchSummaryRow
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; } = string.Empty;
            public string City { get; set; } = string.Empty;
            public int OrdersCount { get; set; }
            public int OpenRequestsCount { get; set; }
            public int LowStockVariants { get; set; }
        }

        public class BranchOption
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; } = string.Empty;
        }

        public class OrderMonitorRow
        {
            public int OrderId { get; set; }
            public DateTime OrderDate { get; set; }
            public string CustomerName { get; set; } = string.Empty;
            public string BranchName { get; set; } = string.Empty;
            public string OrderType { get; set; } = string.Empty;
            public string OrderStatus { get; set; } = string.Empty;
            public decimal TotalAmount { get; set; }
        }

        public class OrderDetailView
        {
            public int OrderId { get; set; }
            public DateTime OrderDate { get; set; }
            public string OrderType { get; set; } = string.Empty;
            public string OrderStatus { get; set; } = string.Empty;
            public decimal TotalAmount { get; set; }
            public string CustomerName { get; set; } = string.Empty;
            public string CustomerEmail { get; set; } = string.Empty;
            public string CustomerPhone { get; set; } = string.Empty;
            public string BranchName { get; set; } = string.Empty;
            public string PaymentMethod { get; set; } = string.Empty;
            public decimal AmountPaid { get; set; }
            public List<OrderLineItemRow> Items { get; set; } = new();
        }

        public class OrderLineItemRow
        {
            public string Sku { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string Size { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal LineTotal { get; set; }
        }
    }
}
