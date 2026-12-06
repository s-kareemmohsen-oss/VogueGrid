using System;
using System.Collections.Generic;
using System.Linq;
using VogueGrid.Models;

namespace VogueGrid.Services
{
    // In-memory Session Mock Service preserving active cart & order history state across postbacks
    public class MockDataService
    {
        private static List<CartItem> _cart = new List<CartItem>
        {
            new CartItem { SKU = "SKU-001", ItemName = "Classic Cotton Oxford Shirt", Color = "Blue", Size = "M", UnitPrice = 45.00m, Quantity = 1 },
            new CartItem { SKU = "SKU-014", ItemName = "Slim-Fit Denim Trousers", Color = "Dark Indigo", Size = "L", UnitPrice = 65.00m, Quantity = 1 },
            new CartItem { SKU = "SKU-007", ItemName = "Tailored Wool Blazer", Color = "Charcoal Gray", Size = "L", UnitPrice = 120.00m, Quantity = 1 }
        };

        private static List<StoreBranch> _branches = new List<StoreBranch>
        {
            new StoreBranch { BranchId = 1, BranchName = "Branch 01 — Cairo Flagship", City = "Cairo" },
            new StoreBranch { BranchId = 2, BranchName = "Branch 02 — Mall of Arabia", City = "Giza" },
            new StoreBranch { BranchId = 3, BranchName = "Branch 03 — San Stefano Boutique", City = "Alexandria" }
        };

        private static List<Order> _orders = new List<Order>
        {
            new Order
            {
                OrderId = 1014,
                UserId = 5,
                OrderDate = DateTime.Now.AddHours(-3),
                OrderType = "Delivery",
                OrderStatus = "Pending",
                DeliveryStreet = "123 Nile Corniche",
                DeliveryCity = "Cairo",
                PaymentMethod = "Card",
                TotalAmount = 110.00m,
                Items = new List<OrderItem>
                {
                    new OrderItem { SKU = "SKU-001", ItemName = "Classic Cotton Oxford Shirt", Color = "Blue", Size = "M", Quantity = 2, UnitPrice = 45.00m }
                }
            },
            new Order
            {
                OrderId = 1009,
                UserId = 5,
                OrderDate = DateTime.Now.AddDays(-1),
                OrderType = "Store pickup",
                OrderStatus = "Shipped",
                BranchId = 1,
                BranchName = "Branch 01 — Cairo Flagship",
                PaymentMethod = "Cash",
                TotalAmount = 130.00m,
                Items = new List<OrderItem>
                {
                    new OrderItem { SKU = "SKU-014", ItemName = "Slim-Fit Denim Trousers", Color = "Dark Indigo", Size = "L", Quantity = 2, UnitPrice = 65.00m }
                }
            },
            new Order
            {
                OrderId = 1002,
                UserId = 5,
                OrderDate = DateTime.Now.AddDays(-3),
                OrderType = "Delivery",
                OrderStatus = "Delivered",
                DeliveryStreet = "45 El-Tahrir Sq",
                DeliveryCity = "Cairo",
                PaymentMethod = "Card",
                TotalAmount = 130.00m,
                Items = new List<OrderItem>
                {
                    new OrderItem { SKU = "SKU-007", ItemName = "Tailored Wool Blazer", Color = "Charcoal Gray", Size = "L", Quantity = 1, UnitPrice = 120.00m }
                }
            }
        };

        private static int _nextOrderId = 1015;

        public List<CartItem> GetCartItems() => _cart;

        public decimal GetCartSubtotal() => _cart.Sum(i => i.LineTotal);

        public List<StoreBranch> GetBranches() => _branches;

        public void UpdateCartQuantity(string sku, int quantity)
        {
            var item = _cart.FirstOrDefault(i => i.SKU == sku);
            if (item != null)
            {
                if (quantity <= 0)
                    _cart.Remove(item);
                else
                    item.Quantity = quantity;
            }
        }

        public void RemoveFromCart(string sku)
        {
            _cart.RemoveAll(i => i.SKU == sku);
        }

        public int PlaceOrder(string orderType, string? street, string? city, int? branchId, string paymentMethod)
        {
            if (_cart.Count == 0) return 0;

            decimal subtotal = GetCartSubtotal();
            decimal shippingFee = (orderType == "Delivery") ? 10.00m : 0.00m;
            decimal total = subtotal + shippingFee;

            string branchName = null;
            if (orderType == "Store pickup" && branchId.HasValue)
            {
                branchName = _branches.FirstOrDefault(b => b.BranchId == branchId.Value)?.BranchName;
            }

            var order = new Order
            {
                OrderId = _nextOrderId++,
                UserId = 5,
                OrderDate = DateTime.Now,
                OrderType = orderType,
                OrderStatus = "Pending",
                DeliveryStreet = (orderType == "Delivery") ? street : null,
                DeliveryCity = (orderType == "Delivery") ? city : null,
                BranchId = (orderType == "Store pickup") ? branchId : null,
                BranchName = branchName,
                PaymentMethod = paymentMethod,
                TotalAmount = total,
                Items = _cart.Select(c => new OrderItem
                {
                    SKU = c.SKU,
                    ItemName = c.ItemName,
                    Color = c.Color,
                    Size = c.Size,
                    Quantity = c.Quantity,
                    UnitPrice = c.UnitPrice
                }).ToList()
            };

            _orders.Insert(0, order);
            _cart.Clear();

            return order.OrderId;
        }

        public List<Order> GetOrders(string statusFilter = "All")
        {
            if (string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase))
                return _orders;

            return _orders.Where(o => string.Equals(o.OrderStatus, statusFilter, StringComparison.OrdinalIgnoreCase)).ToList();
        }
    }
}
