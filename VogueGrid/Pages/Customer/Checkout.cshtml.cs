using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Customer
{
    public class CheckoutModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public CheckoutModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public List<CartItemViewModel> CartItems { get; set; } = new List<CartItemViewModel>();
        public List<BranchViewModel> AvailableBranches { get; set; } = new List<BranchViewModel>();

        public decimal Subtotal => CartItems.Sum(i => i.LineTotal);
        public decimal ShippingFee => CheckoutInput.OrderType == "Store Pickup" ? 0.00m : 5.00m;
        public decimal OrderTotal => Subtotal + ShippingFee;

        [BindProperty]
        public CheckoutInputModel CheckoutInput { get; set; } = new CheckoutInputModel();

        public class CartItemViewModel
        {
            public string SKU { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string Size { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal LineTotal => Quantity * UnitPrice;
        }

        public class BranchViewModel
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; } = string.Empty;
            public string City { get; set; } = string.Empty;
        }

        public class CheckoutInputModel
        {
            [Required]
            public string OrderType { get; set; } = "Delivery"; // Delivery or Store Pickup

            public string? AddressStreet { get; set; }
            public string? AddressCity { get; set; }

            public int? FulfillingBranchId { get; set; }

            [Required]
            public string PaymentMethod { get; set; } = "Cash"; // Cash or Card
        }

        public async Task<IActionResult> OnGetAsync()
        {
            // Simulate reading active Customer session User_ID (e.g., User_ID = 101)
            int customerUserId = HttpContext.Session.GetInt32("User_ID") ?? 101;

            await LoadCartItemsAsync(customerUserId);
            await LoadBranchesAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostUpdateQuantityAsync(string sku, int quantity)
        {
            int customerUserId = HttpContext.Session.GetInt32("User_ID") ?? 101;

            if (quantity <= 0)
            {
                await RemoveCartItemAsync(customerUserId, sku);
            }
            else
            {
                await UpdateCartItemQuantityAsync(customerUserId, sku, quantity);
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostRemoveItemAsync(string sku)
        {
            int customerUserId = HttpContext.Session.GetInt32("User_ID") ?? 101;
            await RemoveCartItemAsync(customerUserId, sku);
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostPlaceOrderAsync()
        {
            int customerUserId = HttpContext.Session.GetInt32("User_ID") ?? 101;
            await LoadCartItemsAsync(customerUserId);

            if (!CartItems.Any())
            {
                TempData["ErrorMessage"] = "Cannot place order with an empty cart.";
                return RedirectToPage();
            }

            if (CheckoutInput.OrderType == "Delivery" && (string.IsNullOrWhiteSpace(CheckoutInput.AddressStreet) || string.IsNullOrWhiteSpace(CheckoutInput.AddressCity)))
            {
                ModelState.AddModelError("CheckoutInput.AddressStreet", "Street and City are required for Home Delivery.");
                await LoadBranchesAsync();
                return Page();
            }

            string connStr = _configuration.GetConnectionString("DefaultConnection")!;

            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Insert into CUSTOMER_ORDER
                        string insertOrderSql = @"
                            INSERT INTO CUSTOMER_ORDER (Customer_ID, Order_Date, Total_Amount, Order_Type, Order_Status, Fulfilling_Branch_ID, Address_Street, Address_City)
                            OUTPUT INSERTED.Order_ID
                            VALUES (@CustomerId, GETDATE(), @TotalAmount, @OrderType, 'Processing', @BranchId, @Street, @City);";

                        int newOrderId;
                        using (var cmd = new SqlCommand(insertOrderSql, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@CustomerId", customerUserId);
                            cmd.Parameters.AddWithValue("@TotalAmount", OrderTotal);
                            cmd.Parameters.AddWithValue("@OrderType", CheckoutInput.OrderType);
                            cmd.Parameters.AddWithValue("@BranchId", (object?)CheckoutInput.FulfillingBranchId ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@Street", (object?)CheckoutInput.AddressStreet ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@City", (object?)CheckoutInput.AddressCity ?? DBNull.Value);

                            newOrderId = (int)(await cmd.ExecuteScalarAsync())!;
                        }

                        // 2. Insert line items into ORDER_ITEM weak entity
                        foreach (var item in CartItems)
                        {
                            string insertItemSql = @"
                                INSERT INTO ORDER_ITEM (Order_ID, SKU, Quantity, Unit_Price)
                                VALUES (@OrderId, @SKU, @Quantity, @UnitPrice);";

                            using (var itemCmd = new SqlCommand(insertItemSql, conn, transaction))
                            {
                                itemCmd.Parameters.AddWithValue("@OrderId", newOrderId);
                                itemCmd.Parameters.AddWithValue("@SKU", item.SKU);
                                itemCmd.Parameters.AddWithValue("@Quantity", item.Quantity);
                                itemCmd.Parameters.AddWithValue("@UnitPrice", item.UnitPrice);

                                await itemCmd.ExecuteNonQueryAsync();
                            }
                        }

                        // 3. Create PAYMENT record
                        string insertPaymentSql = @"
                            INSERT INTO PAYMENT (Order_ID, Payment_Date, Amount_Paid, Payment_Method, Payment_Status)
                            VALUES (@OrderId, GETDATE(), @Amount, @PaymentMethod, 'Paid');";

                        using (var payCmd = new SqlCommand(insertPaymentSql, conn, transaction))
                        {
                            payCmd.Parameters.AddWithValue("@OrderId", newOrderId);
                            payCmd.Parameters.AddWithValue("@Amount", OrderTotal);
                            payCmd.Parameters.AddWithValue("@PaymentMethod", CheckoutInput.PaymentMethod);

                            await payCmd.ExecuteNonQueryAsync();
                        }

                        // 4. Clear Customer Session Cart
                        string clearCartSql = "DELETE FROM CART_ITEM WHERE Customer_ID = @CustomerId;";
                        using (var clearCmd = new SqlCommand(clearCartSql, conn, transaction))
                        {
                            clearCmd.Parameters.AddWithValue("@CustomerId", customerUserId);
                            await clearCmd.ExecuteNonQueryAsync();
                        }

                        transaction.Commit();

                        return RedirectToPage("/Customer/Orders", new { selectedOrderId = newOrderId });
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        TempData["ErrorMessage"] = "An error occurred while processing your order. Please try again.";
                        await LoadBranchesAsync();
                        return Page();
                    }
                }
            }
        }

        private async Task LoadCartItemsAsync(int customerUserId)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = @"
                    SELECT c.SKU, ci.Item_Name, pv.Color, pv.Size, c.Quantity, ci.Base_Price
                    FROM CART_ITEM c
                    JOIN PRODUCT_VARIANT pv ON c.SKU = pv.SKU
                    JOIN CLOTHING_ITEM ci ON pv.Item_ID = ci.Item_ID
                    WHERE c.Customer_ID = @CustomerId;";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerId", customerUserId);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        CartItems.Clear();
                        while (await reader.ReadAsync())
                        {
                            CartItems.Add(new CartItemViewModel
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

        private async Task LoadBranchesAsync()
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = "SELECT Branch_ID, Branch_Name, City FROM STORE_BRANCH;";
                using (var cmd = new SqlCommand(sql, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    AvailableBranches.Clear();
                    while (await reader.ReadAsync())
                    {
                        AvailableBranches.Add(new BranchViewModel
                        {
                            BranchId = reader.GetInt32(0),
                            BranchName = reader.GetString(1),
                            City = reader.GetString(2)
                        });
                    }
                }
            }
        }

        private async Task UpdateCartItemQuantityAsync(int customerUserId, string sku, int quantity)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = "UPDATE CART_ITEM SET Quantity = @Quantity WHERE Customer_ID = @CustomerId AND SKU = @SKU;";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Quantity", quantity);
                    cmd.Parameters.AddWithValue("@CustomerId", customerUserId);
                    cmd.Parameters.AddWithValue("@SKU", sku);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }

        private async Task RemoveCartItemAsync(int customerUserId, string sku)
        {
            string connStr = _configuration.GetConnectionString("DefaultConnection")!;
            using (var conn = new SqlConnection(connStr))
            {
                await conn.OpenAsync();
                string sql = "DELETE FROM CART_ITEM WHERE Customer_ID = @CustomerId AND SKU = @SKU;";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerId", customerUserId);
                    cmd.Parameters.AddWithValue("@SKU", sku);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }
    }
}
