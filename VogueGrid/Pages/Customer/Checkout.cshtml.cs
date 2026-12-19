using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Customer
{
    public class CheckoutModel : PageModel
    {
        private readonly string _connectionString;
        private const string CartSessionKey = "VogueGridCart";

        public CheckoutModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("VogueGridDB")
                ?? throw new InvalidOperationException("Connection string 'VogueGridDB' not found.");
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
            public string OrderType { get; set; } = "Delivery";

            public string? AddressStreet { get; set; }
            public string? AddressCity { get; set; }

            public int? FulfillingBranchId { get; set; }

            [Required]
            public string PaymentMethod { get; set; } = "Cash";

            // Credit Card fields (validated when PaymentMethod == "Credit Card")
            public string? CardHolderName { get; set; }
            public string? CardNumber { get; set; }
            public string? CardExpiry { get; set; }
            public string? CardCvv { get; set; }
        }

        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetInt32("AccountID") == null)
            {
                TempData["ErrorMessage"] = "Please log in to view your cart.";
                return RedirectToPage("../Index");
            }

            LoadData();
            return Page();
        }

        public IActionResult OnPostUpdateQuantity(string sku, int quantity)
        {
            var cart = GetCartFromSession();
            var existing = cart.FirstOrDefault(i => i.SKU == sku);
            if (existing != null)
            {
                if (quantity <= 0)
                    cart.Remove(existing);
                else
                    existing.Quantity = quantity;

                SaveCartToSession(cart);
            }

            return RedirectToPage();
        }

        public IActionResult OnPostRemoveItem(string sku)
        {
            var cart = GetCartFromSession();
            cart.RemoveAll(i => i.SKU == sku);
            SaveCartToSession(cart);
            return RedirectToPage();
        }

        public IActionResult OnPostRestoreDemoCart()
        {
            var cart = new List<CartItemViewModel>();

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                const string sql = @"
                    SELECT TOP 3
                        pv.SKU,
                        ci.Item_Name,
                        pv.Color,
                        pv.Item_Size,
                        ci.Base_Price
                    FROM Product_Variant pv
                    INNER JOIN Clothing_Item ci ON pv.Item_ID = ci.Item_ID;";

                using var cmd = new SqlCommand(sql, conn);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    cart.Add(new CartItemViewModel
                    {
                        SKU = reader.GetString(0),
                        ItemName = reader.GetString(1),
                        Color = reader.GetString(2),
                        Size = reader.GetString(3),
                        UnitPrice = reader.GetDecimal(4),
                        Quantity = 1
                    });
                }
            }

            SaveCartToSession(cart);
            return RedirectToPage();
        }

        public IActionResult OnPostPlaceOrder()
        {
            LoadData();

            if (!CartItems.Any())
            {
                TempData["ErrorMessage"] = "Cannot place order with an empty cart.";
                return RedirectToPage();
            }

            if (CheckoutInput.OrderType == "Delivery" &&
                (string.IsNullOrWhiteSpace(CheckoutInput.AddressStreet) || string.IsNullOrWhiteSpace(CheckoutInput.AddressCity)))
            {
                ModelState.AddModelError("CheckoutInput.AddressStreet", "Street and City are required for Home Delivery.");
                return Page();
            }

            if (CheckoutInput.OrderType == "Store Pickup" && !CheckoutInput.FulfillingBranchId.HasValue)
            {
                ModelState.AddModelError("CheckoutInput.FulfillingBranchId", "Please select a store branch for pickup.");
                return Page();
            }

            string normalizedCardNumber = Regex.Replace(CheckoutInput.CardNumber ?? string.Empty, @"\s+", "");
            string normalizedCvv = (CheckoutInput.CardCvv ?? string.Empty).Trim();
            string normalizedExpiry = (CheckoutInput.CardExpiry ?? string.Empty).Trim();
            string normalizedHolder = (CheckoutInput.CardHolderName ?? string.Empty).Trim();

            if (CheckoutInput.PaymentMethod == "Credit Card")
            {
                if (string.IsNullOrWhiteSpace(normalizedHolder))
                    ModelState.AddModelError("CheckoutInput.CardHolderName", "Cardholder name is required.");

                if (!Regex.IsMatch(normalizedCardNumber, @"^\d{16}$"))
                    ModelState.AddModelError("CheckoutInput.CardNumber", "Card number must be exactly 16 digits.");

                if (!Regex.IsMatch(normalizedExpiry, @"^(0[1-9]|1[0-2])\/\d{2}$"))
                    ModelState.AddModelError("CheckoutInput.CardExpiry", "Expiry date must be in MM/YY format.");

                if (!Regex.IsMatch(normalizedCvv, @"^\d{3,4}$"))
                    ModelState.AddModelError("CheckoutInput.CardCvv", "CVV must be 3 or 4 digits.");

                if (!ModelState.IsValid)
                    return Page();
            }

            int? sessionCustomerId = HttpContext.Session.GetInt32("AccountID");
            if (sessionCustomerId == null)
            {
                TempData["ErrorMessage"] = "Please log in to place an order.";
                return RedirectToPage("/Index");
            }
            int customerId = sessionCustomerId.Value;

            int branchId = CheckoutInput.OrderType == "Store Pickup"
                ? CheckoutInput.FulfillingBranchId!.Value
                : (AvailableBranches.FirstOrDefault()?.BranchId ?? 1);

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                // 1. Insert into Payment (with card info when Credit Card is selected)
                const string paymentSql = @"
                    DECLARE @NewPaymentId INT = ISNULL((SELECT MAX(Payment_ID) FROM Payment), 0) + 1;
                    INSERT INTO Payment
                        (Payment_ID, Payment_Date, Amount_Paid, Payment_Method, Card_Holder_Name, Card_Number_Last4, Card_Expiry, Card_CVV_Hash)
                    VALUES
                        (@NewPaymentId, GETDATE(), @AmountPaid, @PaymentMethod, @CardHolderName, @CardLast4, @CardExpiry, @CardCvv);
                    SELECT @NewPaymentId;";

                bool isCard = CheckoutInput.PaymentMethod == "Credit Card";
                string? cardLast4 = isCard ? normalizedCardNumber[^4..] : null;

                int paymentId;
                using (var cmd = new SqlCommand(paymentSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@AmountPaid", OrderTotal);
                    cmd.Parameters.AddWithValue("@PaymentMethod", CheckoutInput.PaymentMethod);
                    cmd.Parameters.AddWithValue("@CardHolderName", isCard ? normalizedHolder : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@CardLast4", isCard ? cardLast4! : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@CardExpiry", isCard ? normalizedExpiry : (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@CardCvv", isCard ? normalizedCvv : (object)DBNull.Value);
                    paymentId = (int)cmd.ExecuteScalar();
                }

                // 2. Insert into Customer_Order
                const string orderSql = @"
                    DECLARE @NewOrderId INT = ISNULL((SELECT MAX(Order_ID) FROM Customer_Order), 0) + 1;
                    INSERT INTO Customer_Order
                        (Order_ID, Order_Date, Total_Amount, Order_Type, Order_Status, Customer_ID, Branch_ID, Sales_Associate_ID, Payment_ID)
                    VALUES
                        (@NewOrderId, GETDATE(), @TotalAmount, @OrderType, 'Pending', @CustomerId, @BranchId, NULL, @PaymentId);
                    SELECT @NewOrderId;";

                string dbOrderType = CheckoutInput.OrderType == "Store Pickup" ? "In-Store" : "Online";

                int orderId;
                using (var cmd = new SqlCommand(orderSql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@TotalAmount", OrderTotal);
                    cmd.Parameters.AddWithValue("@OrderType", dbOrderType);
                    cmd.Parameters.AddWithValue("@CustomerId", customerId);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@PaymentId", paymentId);
                    orderId = (int)cmd.ExecuteScalar();
                }

                // 3. Insert into Order_Item & decrement Stocks
                const string itemSql = @"
                    INSERT INTO Order_Item (Order_ID, SKU, Quantity, Unit_Price)
                    VALUES (@OrderId, @SKU, @Quantity, @UnitPrice);";

                const string stockSql = @"
                    UPDATE Stocks
                    SET Quantity_In_Stock = CASE
                        WHEN Quantity_In_Stock >= @Quantity THEN Quantity_In_Stock - @Quantity
                        ELSE Quantity_In_Stock
                    END
                    WHERE Branch_ID = @BranchId AND SKU = @SKU;";

                foreach (var item in CartItems)
                {
                    using (var cmd = new SqlCommand(itemSql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@OrderId", orderId);
                        cmd.Parameters.AddWithValue("@SKU", item.SKU);
                        cmd.Parameters.AddWithValue("@Quantity", item.Quantity);
                        cmd.Parameters.AddWithValue("@UnitPrice", item.UnitPrice);
                        cmd.ExecuteNonQuery();
                    }

                    using (var cmd = new SqlCommand(stockSql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@BranchId", branchId);
                        cmd.Parameters.AddWithValue("@SKU", item.SKU);
                        cmd.Parameters.AddWithValue("@Quantity", item.Quantity);
                        cmd.ExecuteNonQuery();
                    }
                }

                tx.Commit();
                HttpContext.Session.Remove(CartSessionKey);

                TempData["SuccessMessage"] = $"Order #ORD-{orderId} placed successfully!";
                return RedirectToPage("/Customer/MyOrders", new { selectedOrderId = orderId });
            }
            catch (SqlException ex)
            {
                tx.Rollback();
                TempData["ErrorMessage"] = $"Database error while placing order: {ex.Message}";
                return Page();
            }
        }

        private void LoadData()
        {
            CartItems = GetCartFromSession();
            AvailableBranches = LoadBranchesFromDb();
        }

        private List<BranchViewModel> LoadBranchesFromDb()
        {
            var branches = new List<BranchViewModel>();

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            const string sql = "SELECT Branch_ID, Branch_Name, City FROM Store_Branch ORDER BY Branch_ID;";

            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                branches.Add(new BranchViewModel
                {
                    BranchId = reader.GetInt32(0),
                    BranchName = reader.GetString(1),
                    City = reader.GetString(2)
                });
            }

            return branches;
        }

        private List<CartItemViewModel> GetCartFromSession()
        {
            var json = HttpContext.Session.GetString(CartSessionKey);
            if (string.IsNullOrEmpty(json))
                return new List<CartItemViewModel>();

            return JsonSerializer.Deserialize<List<CartItemViewModel>>(json) ?? new List<CartItemViewModel>();
        }

        private void SaveCartToSession(List<CartItemViewModel> cart)
        {
            var json = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString(CartSessionKey, json);
        }
    }
}
