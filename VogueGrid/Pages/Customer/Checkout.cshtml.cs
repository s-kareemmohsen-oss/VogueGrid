using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VogueGrid.Pages
{
    public class CheckoutModel: PageModel
    {
        // Inline Models (Self-contained: No separate Models/ or Services/ folders)
        public class CartItem
        {
            public string SKU { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string Size { get; set; } = string.Empty;
            public decimal UnitPrice { get; set; }
            public int Quantity { get; set; }
            public decimal LineTotal => UnitPrice * Quantity;
        }

        public class StoreBranch
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; } = string.Empty;
            public string City { get; set; } = string.Empty;
        }

        public class CheckoutInputModel
        {
            public string OrderType { get; set; } = "Delivery"; // "Delivery" or "Store pickup"
            public string? DeliveryStreet { get; set; } = "123 Nile Street";
            public string? DeliveryCity { get; set; } = "Giza";
            public int? BranchId { get; set; } = 1;
            public string PaymentMethod { get; set; } = "Card"; // "Card" or "Cash"
            public string? CardNumber { get; set; } = "**** **** **** 4242";
            public string? CardHolder { get; set; } = "Sarah Ahmed";
        }

        public List<CartItem> CartItems { get; set; } = new List<CartItem>();
        public List<StoreBranch> Branches { get; set; } = new List<StoreBranch>();
        public decimal Subtotal => CartItems.Sum(x => x.LineTotal);
        public decimal DeliveryFee { get; set; } = 10.00m;
        public decimal TotalAmount => Subtotal + (Input.OrderType == "Delivery" ? DeliveryFee : 0m);

        [BindProperty]
        public CheckoutInputModel Input { get; set; } = new CheckoutInputModel();

        public void OnGet()
        {
            LoadData();
        }

        public IActionResult OnPostUpdateQuantity(string sku, int quantity)
        {
            LoadData();
            var item = CartItems.FirstOrDefault(x => x.SKU == sku);
            if (item != null)
            {
                item.Quantity = quantity;
            }
            return Page();
        }

        public IActionResult OnPostRemoveItem(string sku)
        {
            LoadData();
            CartItems.RemoveAll(x => x.SKU == sku);
            return Page();
        }

        // Server-Side handler for fulfillment toggle (No JS)
        public IActionResult OnPostSetOrderType(string orderType)
        {
            Input.OrderType = orderType;
            LoadData();
            return Page();
        }

        // Server-Side handler for payment method toggle (No JS)
        public IActionResult OnPostSetPaymentMethod(string paymentMethod)
        {
            Input.PaymentMethod = paymentMethod;
            LoadData();
            return Page();
        }

        public IActionResult OnPostPlaceOrder()
        {
            LoadData();
            if (CartItems.Count == 0)
            {
                ModelState.AddModelError("", "Your shopping cart is empty.");
                return Page();
            }

            return RedirectToPage("MyOrders", new { orderId = 101 });
        }

        // Self-contained data initialization
        private void LoadData()
        {
            if (CartItems.Count == 0)
            {
                CartItems = new List<CartItem>
                {
                    new CartItem { SKU = "VG-SH-001", ItemName = "Classic Oxford Cotton Shirt", Color = "Blue", Size = "M", UnitPrice = 45.00m, Quantity = 2 },
                    new CartItem { SKU = "VG-TR-004", ItemName = "Slim Fit Denim Trousers", Color = "Dark Indigo", Size = "L", UnitPrice = 65.00m, Quantity = 1 }
                };
            }

            Branches = new List<StoreBranch>
            {
                new StoreBranch { BranchId = 1, BranchName = "Downtown Branch", City = "Cairo" },
                new StoreBranch { BranchId = 2, BranchName = "Mall of Arabia Branch", City = "Giza" },
                new StoreBranch { BranchId = 3, BranchName = "San Stefano Branch", City = "Alexandria" }
            };
        }
    }
}
