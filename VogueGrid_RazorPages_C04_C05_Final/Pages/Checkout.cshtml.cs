using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VogueGrid.Models;
using VogueGrid.Services;

namespace VogueGrid.Pages
{
    public class CheckoutModel : PageModel
    {
        private readonly MockDataService _dataService;

        public CheckoutModel()
        {
            _dataService = new MockDataService();
        }

        public List<CartItem> CartItems { get; set; } = new List<CartItem>();
        public List<StoreBranch> Branches { get; set; } = new List<StoreBranch>();
        public decimal Subtotal { get; set; }
        public decimal DeliveryFee { get; set; } = 10.00m;
        
        // Calculated property for Grand Total based on selected order type
        public decimal TotalAmount => Subtotal + (Input.OrderType == "Delivery" ? DeliveryFee : 0m);

        [BindProperty]
        public CheckoutInputModel Input { get; set; } = new CheckoutInputModel();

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

        public void OnGet()
        {
            LoadData();
        }

        public IActionResult OnPostUpdateQuantity(string sku, int quantity)
        {
            _dataService.UpdateCartQuantity(sku, quantity);
            LoadData();
            return Page();
        }

        public IActionResult OnPostRemoveItem(string sku)
        {
            _dataService.RemoveFromCart(sku);
            LoadData();
            return Page();
        }

        // Handler to switch fulfillment type (Delivery vs Store Pickup) purely server-side without JS
        public IActionResult OnPostSetOrderType(string orderType)
        {
            Input.OrderType = orderType;
            LoadData();
            return Page();
        }

        // Handler to switch payment method (Card vs Cash) purely server-side without JS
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

            int newOrderId = _dataService.PlaceOrder(
                Input.OrderType,
                Input.DeliveryStreet,
                Input.DeliveryCity,
                Input.BranchId,
                Input.PaymentMethod
            );

            return RedirectToPage("MyOrders", new { orderId = newOrderId });
        }

        private void LoadData()
        {
            CartItems = _dataService.GetCartItems();
            Subtotal = _dataService.GetCartSubtotal();
            Branches = _dataService.GetBranches();
        }
    }
}
