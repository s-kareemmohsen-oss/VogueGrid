using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VogueGrid.Pages
{
    public class MyOrdersModel : PageModel
    {
        // Inline Models (Self-contained, no external Models/ folder)
        public class OrderItem
        {
            public string SKU { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string Size { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal LineTotal => UnitPrice * Quantity;
        }

        public class Order
        {
            public int OrderId { get; set; }
            public DateTime OrderDate { get; set; }
            public decimal TotalAmount { get; set; }
            public string OrderType { get; set; } = "Delivery";
            public string OrderStatus { get; set; } = "Pending";
            public string PaymentMethod { get; set; } = "Card";
            public List<OrderItem> Items { get; set; } = new List<OrderItem>();
        }

        public List<Order> Orders { get; set; } = new List<Order>();
        public string StatusFilter { get; set; } = "All";
        public string? SuccessMessage { get; set; }

        public void OnGet(string? status = "All", int? orderId = null)
        {
            StatusFilter = status ?? "All";

            if (orderId.HasValue)
            {
                SuccessMessage = $"Order #VG-{orderId.Value} has been placed successfully!";
            }

            var allOrders = GetMockOrders();

            if (StatusFilter != "All")
            {
                Orders = allOrders.Where(o => o.OrderStatus.Equals(StatusFilter, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            else
            {
                Orders = allOrders;
            }
        }

        // Inline Data Source (Self-contained, no external Services/ folder)
        private List<Order> GetMockOrders()
        {
            return new List<Order>
            {
                new Order
                {
                    OrderId = 101,
                    OrderDate = DateTime.Now.AddMinutes(-30),
                    TotalAmount = 165.00m,
                    OrderType = "Delivery",
                    OrderStatus = "Pending",
                    PaymentMethod = "Card",
                    Items = new List<OrderItem>
                    {
                        new OrderItem { SKU = "VG-SH-001", ItemName = "Classic Oxford Cotton Shirt", Color = "Blue", Size = "M", Quantity = 2, UnitPrice = 45.00m },
                        new OrderItem { SKU = "VG-TR-004", ItemName = "Slim Fit Denim Trousers", Color = "Dark Indigo", Size = "L", Quantity = 1, UnitPrice = 65.00m }
                    }
                },
                new Order
                {
                    OrderId = 100,
                    OrderDate = DateTime.Now.AddDays(-2),
                    TotalAmount = 120.00m,
                    OrderType = "Store pickup",
                    OrderStatus = "Shipped",
                    PaymentMethod = "Cash",
                    Items = new List<OrderItem>
                    {
                        new OrderItem { SKU = "VG-BL-009", ItemName = "Tailored Wool Blazer", Color = "Charcoal", Size = "XL", Quantity = 1, UnitPrice = 120.00m }
                    }
                }
            };
        }
    }
}
