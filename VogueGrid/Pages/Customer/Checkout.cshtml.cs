using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VogueGrid.Pages.Customer
{
    public class CheckoutModel : PageModel
    {
        public List<CartItemViewModel> CartItems { get; set; } = new List<CartItemViewModel>();
        public List<BranchViewModel> AvailableBranches { get; set; } = new List<BranchViewModel>();

        public decimal Subtotal => CartItems.Sum(i => i.LineTotal);
        public decimal ShippingFee => CheckoutInput.OrderType == "Store Pickup" ? 0.00m : 5.00m;
        public decimal OrderTotal => Subtotal + ShippingFee;

        [BindProperty]
        public CheckoutInputModel CheckoutInput { get; set; } = new CheckoutInputModel();

        // In-memory mock cart & branches so the GUI works standalone without a database
        private static List<CartItemViewModel> _mockCart = CreateDefaultMockCart();

        private static readonly List<BranchViewModel> _mockBranches = new List<BranchViewModel>
        {
            new BranchViewModel { BranchId = 1, BranchName = "Branch 01 — Zamalek Flagship", City = "Cairo" },
            new BranchViewModel { BranchId = 2, BranchName = "Branch 02 — Mall of Arabia", City = "6th of October" },
            new BranchViewModel { BranchId = 3, BranchName = "Branch 03 — New Cairo Festival", City = "New Cairo" }
        };

        private static List<CartItemViewModel> CreateDefaultMockCart() => new List<CartItemViewModel>
        {
            new CartItemViewModel { SKU = "SKU-001", ItemName = "Item 01 — Tailored Overshirt", Color = "Gray", Size = "M", Quantity = 1, UnitPrice = 80.00m },
            new CartItemViewModel { SKU = "SKU-004", ItemName = "Structured Wool Overcoat", Color = "Charcoal", Size = "L", Quantity = 1, UnitPrice = 185.00m },
            new CartItemViewModel { SKU = "SKU-011", ItemName = "Ribbed Merino Turtleneck", Color = "Sand", Size = "M", Quantity = 2, UnitPrice = 60.00m }
        };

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
        }

        public IActionResult OnGet()
        {
            LoadMockData();
            return Page();
        }

        public IActionResult OnPostUpdateQuantity(string sku, int quantity)
        {
            var existing = _mockCart.FirstOrDefault(i => i.SKU == sku);
            if (existing != null)
            {
                if (quantity <= 0)
                {
                    _mockCart.Remove(existing);
                }
                else
                {
                    existing.Quantity = quantity;
                }
            }

            return RedirectToPage();
        }

        public IActionResult OnPostRemoveItem(string sku)
        {
            _mockCart.RemoveAll(i => i.SKU == sku);
            return RedirectToPage();
        }

        public IActionResult OnPostRestoreDemoCart()
        {
            _mockCart = CreateDefaultMockCart();
            return RedirectToPage();
        }

        public IActionResult OnPostPlaceOrder()
        {
            LoadMockData();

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

            _mockCart.Clear();
            TempData["SuccessMessage"] = "Mock order #ORD-1043 placed successfully (no database connected)!";
            return RedirectToPage("/Customer/MyOrders", new { selectedOrderId = 1042 });
        }

        private void LoadMockData()
        {
            CartItems = _mockCart.ToList();
            AvailableBranches = _mockBranches.ToList();
        }
    }
}