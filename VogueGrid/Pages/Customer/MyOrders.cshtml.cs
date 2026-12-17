using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Customer
{
    public class MyOrdersModel : PageModel
    {
        private readonly string _connectionString;

        public MyOrdersModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("VogueGridDB")
                ?? throw new InvalidOperationException("Connection string 'VogueGridDB' not found.");
        }

        public List<OrderSummaryViewModel> CustomerOrders { get; set; } = new List<OrderSummaryViewModel>();
        public int? SelectedOrderId { get; set; }
        public OrderSummaryViewModel? SelectedOrder { get; set; }
        public List<OrderItemDetailViewModel> SelectedOrderItems { get; set; } = new List<OrderItemDetailViewModel>();
        public PaymentDetailViewModel? SelectedPayment { get; set; }
        public List<ReturnRequestViewModel> ReturnRequests { get; set; } = new List<ReturnRequestViewModel>();

        [BindProperty]
        public ReturnInputModel ReturnInput { get; set; } = new ReturnInputModel();

        public class OrderSummaryViewModel
        {
            public int OrderId { get; set; }
            public DateTime OrderDate { get; set; }
            public decimal TotalAmount { get; set; }
            public string OrderType { get; set; } = string.Empty;
            public string OrderStatus { get; set; } = string.Empty;
            public int? FulfillingBranchId { get; set; }
            public string? BranchName { get; set; }
            public int? PaymentId { get; set; }
            public string? AddressStreet { get; set; }
            public string? AddressCity { get; set; }
        }

        public class OrderItemDetailViewModel
        {
            public string SKU { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string Size { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal LineTotal => Quantity * UnitPrice;
        }

        public class PaymentDetailViewModel
        {
            public int PaymentId { get; set; }
            public DateTime PaymentDate { get; set; }
            public decimal AmountPaid { get; set; }
            public string PaymentMethod { get; set; } = string.Empty;
            public string PaymentStatus { get; set; } = string.Empty;
        }

        public class ReturnRequestViewModel
        {
            public int ReturnId { get; set; }
            public int OrderId { get; set; }
            public string SKU { get; set; } = string.Empty;
            public string RequestType { get; set; } = string.Empty;
            public string RequestStatus { get; set; } = string.Empty;
            public DateTime RequestDate { get; set; }
            public string Reason { get; set; } = string.Empty;
        }

        public class ReturnInputModel
        {
            [Required]
            public string SKU { get; set; } = string.Empty;

            [Required]
            public string RequestType { get; set; } = "Return";

            [Required]
            [Range(1, 10)]
            public int Quantity { get; set; } = 1;

            [Required]
            public string Reason { get; set; } = string.Empty;

            public string? RequestedSKU { get; set; }
        }

        public IActionResult OnGet(int? selectedOrderId)
        {
            LoadDataFromDb(selectedOrderId);
            return Page();
        }

        public IActionResult OnPostSubmitReturn(int orderId)
        {
            if (!ModelState.IsValid)
            {
                LoadDataFromDb(orderId);
                return Page();
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                string finalReason = string.IsNullOrWhiteSpace(ReturnInput.RequestedSKU)
                    ? ReturnInput.Reason.Trim()
                    : $"{ReturnInput.Reason.Trim()} (Requested replacement: {ReturnInput.RequestedSKU.Trim()})";

                // Generate next Return_ID and insert into Return_Exchange
                // Handled_By is left NULL until a Sales Associate reviews it
                const string sql = @"
                    DECLARE @NewReturnId INT = ISNULL((SELECT MAX(Return_ID) FROM Return_Exchange), 0) + 1;
                    INSERT INTO Return_Exchange
                        (Return_ID, Request_Type, Request_Date, Request_Status, Reason, Quantity, Order_ID, SKU, Handled_By)
                    VALUES
                        (@NewReturnId, @RequestType, GETDATE(), 'Under Review', @Reason, @Quantity, @OrderId, @SKU, NULL);
                    SELECT @NewReturnId;";

                int returnId;
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@RequestType", ReturnInput.RequestType);
                    cmd.Parameters.AddWithValue("@Reason", finalReason);
                    cmd.Parameters.AddWithValue("@Quantity", ReturnInput.Quantity);
                    cmd.Parameters.AddWithValue("@OrderId", orderId);
                    cmd.Parameters.AddWithValue("@SKU", ReturnInput.SKU);
                    returnId = (int)cmd.ExecuteScalar();
                }

                TempData["SuccessMessage"] = $"Return/exchange request #REQ-{returnId} submitted successfully!";
                return RedirectToPage(new { selectedOrderId = orderId });
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = $"Database error while submitting request: {ex.Message}";
                LoadDataFromDb(orderId);
                return Page();
            }
        }

        private void LoadDataFromDb(int? selectedOrderId)
        {
            // Uses logged-in Customer's Account_ID from session (defaults to 1 for testing)
            int customerId = HttpContext.Session.GetInt32("AccountId") ?? 1;

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                // 1. Load Customer Orders
                const string ordersSql = @"
                    SELECT
                        o.Order_ID,
                        o.Order_Date,
                        o.Total_Amount,
                        o.Order_Type,
                        o.Order_Status,
                        o.Branch_ID,
                        b.Branch_Name,
                        o.Payment_ID,
                        c.Address_Street,
                        c.Address_City
                    FROM Customer_Order o
                    LEFT JOIN Store_Branch b ON o.Branch_ID = b.Branch_ID
                    LEFT JOIN Customer c ON o.Customer_ID = c.Account_ID
                    WHERE o.Customer_ID = @CustomerId
                    ORDER BY o.Order_Date DESC, o.Order_ID DESC;";

                using (var cmd = new SqlCommand(ordersSql, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerId", customerId);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        CustomerOrders.Add(new OrderSummaryViewModel
                        {
                            OrderId = reader.GetInt32(0),
                            OrderDate = reader.GetDateTime(1),
                            TotalAmount = reader.GetDecimal(2),
                            OrderType = reader.GetString(3),
                            OrderStatus = reader.GetString(4),
                            FulfillingBranchId = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                            BranchName = reader.IsDBNull(6) ? null : reader.GetString(6),
                            PaymentId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                            AddressStreet = reader.IsDBNull(8) ? "N/A" : reader.GetString(8),
                            AddressCity = reader.IsDBNull(9) ? "N/A" : reader.GetString(9)
                        });
                    }
                }

                // 2. Determine Selected Order
                if (CustomerOrders.Any())
                {
                    SelectedOrderId = selectedOrderId ?? CustomerOrders.First().OrderId;
                    SelectedOrder = CustomerOrders.FirstOrDefault(o => o.OrderId == SelectedOrderId.Value) ?? CustomerOrders.First();
                    SelectedOrderId = SelectedOrder.OrderId;

                    // 3. Load Selected Order Line Items
                    const string itemsSql = @"
                        SELECT
                            oi.SKU,
                            ci.Item_Name,
                            pv.Color,
                            pv.Item_Size,
                            oi.Quantity,
                            oi.Unit_Price
                        FROM Order_Item oi
                        INNER JOIN Product_Variant pv ON oi.SKU = pv.SKU
                        INNER JOIN Clothing_Item ci ON pv.Item_ID = ci.Item_ID
                        WHERE oi.Order_ID = @OrderId;";

                    using (var cmd = new SqlCommand(itemsSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@OrderId", SelectedOrder.OrderId);
                        using var reader = cmd.ExecuteReader();
                        while (reader.Read())
                        {
                            SelectedOrderItems.Add(new OrderItemDetailViewModel
                            {
                                SKU = reader.GetString(0),
                                ItemName = reader.GetString(1),
                                Color = reader.GetString(2),
                                Size = reader.GetString(3),
                                Quantity = reader.GetInt32(4),
                                UnitPrice = reader.GetDecimal(5)
                            });
                        }
                    }

                    // 4. Load Payment Settlement for Selected Order
                    if (SelectedOrder.PaymentId.HasValue)
                    {
                        const string paymentSql = @"
                            SELECT Payment_ID, Payment_Date, Amount_Paid, Payment_Method
                            FROM Payment
                            WHERE Payment_ID = @PaymentId;";

                        using var cmd = new SqlCommand(paymentSql, conn);
                        cmd.Parameters.AddWithValue("@PaymentId", SelectedOrder.PaymentId.Value);
                        using var reader = cmd.ExecuteReader();
                        if (reader.Read())
                        {
                            SelectedPayment = new PaymentDetailViewModel
                            {
                                PaymentId = reader.GetInt32(0),
                                PaymentDate = reader.GetDateTime(1),
                                AmountPaid = reader.GetDecimal(2),
                                PaymentMethod = reader.GetString(3),
                                PaymentStatus = "Settled"
                            };
                        }
                    }
                }

                // 5. Load Return & Exchange Requests for this Customer
                const string returnsSql = @"
                    SELECT
                        r.Return_ID,
                        r.Order_ID,
                        r.SKU,
                        r.Request_Type,
                        r.Request_Status,
                        r.Request_Date,
                        r.Reason
                    FROM Return_Exchange r
                    INNER JOIN Customer_Order o ON r.Order_ID = o.Order_ID
                    WHERE o.Customer_ID = @CustomerId
                    ORDER BY r.Request_Date DESC, r.Return_ID DESC;";

                using (var cmd = new SqlCommand(returnsSql, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerId", customerId);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        ReturnRequests.Add(new ReturnRequestViewModel
                        {
                            ReturnId = reader.GetInt32(0),
                            OrderId = reader.GetInt32(1),
                            SKU = reader.GetString(2),
                            RequestType = reader.GetString(3),
                            RequestStatus = reader.GetString(4),
                            RequestDate = reader.GetDateTime(5),
                            Reason = reader.GetString(6)
                        });
                    }
                }
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = $"Database error while loading orders: {ex.Message}";
            }
        }
    }
}