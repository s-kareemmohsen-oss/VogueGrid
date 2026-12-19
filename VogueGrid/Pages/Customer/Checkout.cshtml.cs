using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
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
        private static readonly string[] AllowedCardTypes = { "Visa", "Mastercard", "Meeza" };

        public CheckoutModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("VogueGridDB")
                ?? throw new InvalidOperationException("Connection string 'VogueGridDB' not found.");
        }

        public List<CartItemViewModel> CartItems { get; set; } = new();
        public List<BranchViewModel> AvailableBranches { get; set; } = new();

        public decimal Subtotal => CartItems.Sum(i => i.LineTotal);
        public decimal ShippingFee => CheckoutInput.OrderType == "Store Pickup" ? 0.00m : 5.00m;
        public decimal OrderTotal => Subtotal + ShippingFee;

        [BindProperty]
        public CheckoutInputModel CheckoutInput { get; set; } = new();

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
            public string OrderType { get; set; } = "Delivery";
            public string? AddressStreet { get; set; }
            public string? AddressCity { get; set; }
            public int? FulfillingBranchId { get; set; }

            public string PaymentMethod { get; set; } = "Cash";

            public string CardType { get; set; } = "Visa";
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
                if (quantity <= 0) cart.Remove(existing);
                else existing.Quantity = quantity;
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
                    SELECT TOP 3 pv.SKU, ci.Item_Name, pv.Color, pv.Item_Size, ci.Base_Price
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
            int? sessionCustomerId = HttpContext.Session.GetInt32("AccountID");
            if (sessionCustomerId == null)
            {
                TempData["ErrorMessage"] = "Please log in to place an order.";
                return RedirectToPage("/Index");
            }
            int customerId = sessionCustomerId.Value;

            LoadData();

            if (!CartItems.Any())
            {
                TempData["ErrorMessage"] = "Cannot place order with an empty cart.";
                return RedirectToPage();
            }

            // ---------- Validation ----------
            bool isPickup = CheckoutInput.OrderType == "Store Pickup";
            bool isCard = CheckoutInput.PaymentMethod == "Credit Card";

            if (CheckoutInput.OrderType != "Delivery" && !isPickup)
                ModelState.AddModelError("CheckoutInput.OrderType", "Invalid order type.");

            if (CheckoutInput.PaymentMethod != "Cash" && !isCard)
                ModelState.AddModelError("CheckoutInput.PaymentMethod", "Invalid payment method.");

            string street = (CheckoutInput.AddressStreet ?? "").Trim();
            string city = (CheckoutInput.AddressCity ?? "").Trim();

            if (!isPickup)
            {
                if (string.IsNullOrWhiteSpace(street))
                    ModelState.AddModelError("CheckoutInput.AddressStreet", "Street address is required for Home Delivery.");
                if (string.IsNullOrWhiteSpace(city))
                    ModelState.AddModelError("CheckoutInput.AddressCity", "City is required for Home Delivery.");
            }
            else
            {
                if (!CheckoutInput.FulfillingBranchId.HasValue ||
                    !AvailableBranches.Any(b => b.BranchId == CheckoutInput.FulfillingBranchId.Value))
                    ModelState.AddModelError("CheckoutInput.FulfillingBranchId", "Please select a store branch for pickup.");
            }

            string cardNumber = Regex.Replace(CheckoutInput.CardNumber ?? "", @"[\s-]", "");
            string cvv = (CheckoutInput.CardCvv ?? "").Trim();
            string expiry = (CheckoutInput.CardExpiry ?? "").Trim();
            string holder = (CheckoutInput.CardHolderName ?? "").Trim();

            if (isCard)
            {
                if (!AllowedCardTypes.Contains(CheckoutInput.CardType))
                    ModelState.AddModelError("CheckoutInput.CardType", "Please select a valid card type.");

                if (string.IsNullOrWhiteSpace(holder))
                    ModelState.AddModelError("CheckoutInput.CardHolderName", "Cardholder name is required.");
                else if (holder.Length > 100)
                    ModelState.AddModelError("CheckoutInput.CardHolderName", "Cardholder name is too long.");

                if (!Regex.IsMatch(cardNumber, @"^\d{16}$"))
                    ModelState.AddModelError("CheckoutInput.CardNumber", "Card number must be exactly 16 digits.");

                if (!Regex.IsMatch(expiry, @"^(0[1-9]|1[0-2])\/\d{2}$"))
                    ModelState.AddModelError("CheckoutInput.CardExpiry", "Expiry date must be in MM/YY format.");
                else if (IsExpired(expiry))
                    ModelState.AddModelError("CheckoutInput.CardExpiry", "This card has expired.");

                if (!Regex.IsMatch(cvv, @"^\d{3,4}$"))
                    ModelState.AddModelError("CheckoutInput.CardCvv", "CVV must be 3 or 4 digits.");
            }

            if (!ModelState.IsValid)
                return Page();

            // ---------- Choose the fulfilling branch ----------
            int branchId;
            if (isPickup)
            {
                branchId = CheckoutInput.FulfillingBranchId!.Value;
            }
            else
            {
                int? deliveryBranch = FindDeliveryBranch();
                if (deliveryBranch == null)
                {
                    ModelState.AddModelError(string.Empty,
                        "No branch currently has enough stock to deliver all items in your cart. Please reduce quantities or remove an item.");
                    return Page();
                }
                branchId = deliveryBranch.Value;
            }

            // Value stored in Payment.Payment_Method (must match the table's CHECK constraint)
            string dbPaymentMethod = isCard
                ? CheckoutInput.CardType
                : (isPickup ? "Cash" : "Cash on Delivery");

            // ---------- Database ----------
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                // 1. Payment (holder name, last 4 digits, expiry only; never the full number or CVV)
                const string paymentSql = @"
                    DECLARE @NewPaymentId INT =
                        ISNULL((SELECT MAX(Payment_ID) FROM Payment WITH (UPDLOCK, HOLDLOCK)), 0) + 1;
                    INSERT INTO Payment
                        (Payment_ID, Payment_Date, Amount_Paid, Payment_Method,
                         Card_Holder_Name, Card_Number_Last4, Card_Expiry)
                    VALUES
                        (@NewPaymentId, GETDATE(), @AmountPaid, @PaymentMethod,
                         @CardHolderName, @CardLast4, @CardExpiry);
                    SELECT @NewPaymentId;";

                int paymentId;
                using (var cmd = new SqlCommand(paymentSql, conn, tx))
                {
                    AddMoney(cmd, "@AmountPaid", OrderTotal);
                    cmd.Parameters.Add("@PaymentMethod", SqlDbType.VarChar, 30).Value = dbPaymentMethod;
                    cmd.Parameters.Add("@CardHolderName", SqlDbType.VarChar, 100).Value = isCard ? holder : DBNull.Value;
                    cmd.Parameters.Add("@CardLast4", SqlDbType.Char, 4).Value = isCard ? cardNumber[^4..] : DBNull.Value;
                    cmd.Parameters.Add("@CardExpiry", SqlDbType.Char, 5).Value = isCard ? expiry : DBNull.Value;
                    paymentId = (int)cmd.ExecuteScalar();
                }

                // 2. Customer_Order (with delivery address; Sales_Associate_ID is NULL for web orders)
                const string orderSql = @"
                    DECLARE @NewOrderId INT =
                        ISNULL((SELECT MAX(Order_ID) FROM Customer_Order WITH (UPDLOCK, HOLDLOCK)), 0) + 1;
                    INSERT INTO Customer_Order
                        (Order_ID, Order_Date, Total_Amount, Order_Type, Order_Status,
                         Customer_ID, Branch_ID, Sales_Associate_ID, Payment_ID,
                         Delivery_Street, Delivery_City)
                    VALUES
                        (@NewOrderId, GETDATE(), @TotalAmount, @OrderType, 'Pending',
                         @CustomerId, @BranchId, NULL,
