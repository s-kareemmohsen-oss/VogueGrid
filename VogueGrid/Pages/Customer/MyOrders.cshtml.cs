using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Customer
{
    public class OrdersModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public OrdersModel(IConfiguration configuration)
        {
            _configuration = configuration;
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

        public async Task<IActionResult> OnGetAsync(int? selectedOrderId)
        {
            int customerUserId = HttpContext.Session.GetInt32("User_ID") ?? 101;

            await LoadOrderHistoryAsync(customerUserId);

            SelectedOrderId = selectedOrderId ?? (CustomerOrders.Count > 0 ? CustomerOrders[0].OrderId : (int?)null);

            if (SelectedOrderId.HasValue)
            {
                SelectedOrder = CustomerOrders.Find(o => o.OrderId == SelectedOrderId.Value);
                await LoadSelectedOrderDetailsAsync(SelectedOrderId.Value);
                await LoadSelectedPaymentAsync(SelectedOrderId.Value);
            }

            await LoadReturnRequestsAsync(customerUserId);

            return Page();
        }

        public async Task<IActionResult> OnPostSubmitReturnAsync(int orderId)
        {
            int customerUserId = HttpContext.Session.GetInt32("User_ID") ?? 101;

            if (!ModelState.IsValid)
            {
                await OnGetAsync(orderId);
                return Page();
            }

            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = @"
                    INSERT INTO RETURN_EXCHANGE (Order_ID, SKU, Customer_ID, Request_Type, Request_Date, Request_Status, Reason, Quantity, Requested_SKU)
                    VALUES (@OrderId, @SKU, @CustomerId, @RequestType, GETDATE(), 'Under Review', @Reason, @Quantity, @RequestedSKU);";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@OrderId", orderId);
                    cmd.Parameters.AddWithValue("@SKU", ReturnInput.SKU);
                    cmd.Parameters.AddWithValue("@CustomerId", customerUserId);
                    cmd.Parameters.AddWithValue("@RequestType", ReturnInput.RequestType);
                    cmd.Parameters.AddWithValue("@Reason", ReturnInput.Reason);
                    cmd.Parameters.AddWithValue("@Quantity", ReturnInput.Quantity);
                    cmd.Parameters.AddWithValue("@RequestedSKU", (object?)ReturnInput.RequestedSKU ?? DBNull.Value);

                    await cmd.ExecuteNonQueryAsync();
                }
            }

            TempData["SuccessMessage"] = "Return/Exchange request submitted successfully!";
            return RedirectToPage(new { selectedOrderId = orderId });
        }

        private async Task LoadOrderHistoryAsync(int customerUserId)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = @"
                    SELECT Order_ID, Order_Date, Total_Amount, Order_Type, Order_Status, Fulfilling_Branch_ID, Address_Street, Address_City
                    FROM CUSTOMER_ORDER
                    WHERE Customer_ID = @CustomerId
                    ORDER BY Order_Date DESC;";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerId", customerUserId);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        CustomerOrders.Clear();
                        while (await reader.ReadAsync())
                        {
                            CustomerOrders.Add(new OrderSummaryViewModel
                            {
                                OrderId = reader.GetInt32(0),
                                OrderDate = reader.GetDateTime(1),
                                TotalAmount = reader.GetDecimal(2),
                                OrderType = reader.GetString(3),
                                OrderStatus = reader.GetString(4),
                                FulfillingBranchId = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                                AddressStreet = reader.IsDBNull(6) ? null : reader.GetString(6),
                                AddressCity = reader.IsDBNull(7) ? null : reader.GetString(7)
                            });
                        }
                    }
                }
            }
        }

        private async Task LoadSelectedOrderDetailsAsync(int orderId)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = @"
                    SELECT oi.SKU, ci.Item_Name, pv.Color, pv.Size, oi.Quantity, oi.Unit_Price
                    FROM ORDER_ITEM oi
                    JOIN PRODUCT_VARIANT pv ON oi.SKU = pv.SKU
                    JOIN CLOTHING_ITEM ci ON pv.Item_ID = ci.Item_ID
                    WHERE oi.Order_ID = @OrderId;";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@OrderId", orderId);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        SelectedOrderItems.Clear();
                        while (await reader.ReadAsync())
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
                }
            }
        }

        private async Task LoadSelectedPaymentAsync(int orderId)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = @"
                    SELECT Payment_ID, Payment_Date, Amount_Paid, Payment_Method, Payment_Status
                    FROM PAYMENT
                    WHERE Order_ID = @OrderId;";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@OrderId", orderId);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            SelectedPayment = new PaymentDetailViewModel
                            {
                                PaymentId = reader.GetInt32(0),
                                PaymentDate = reader.GetDateTime(1),
                                AmountPaid = reader.GetDecimal(2),
                                PaymentMethod = reader.GetString(3),
                                PaymentStatus = reader.GetString(4)
                            };
                        }
                    }
                }
            }
        }

        private async Task LoadReturnRequestsAsync(int customerUserId)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = @"
                    SELECT Return_ID, Order_ID, SKU, Request_Type, Request_Status, Request_Date, Reason
                    FROM RETURN_EXCHANGE
                    WHERE Customer_ID = @CustomerId
                    ORDER BY Request_Date DESC;";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerId", customerUserId);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        ReturnRequests.Clear();
                        while (await reader.ReadAsync())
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
            }
        }
    }
}
