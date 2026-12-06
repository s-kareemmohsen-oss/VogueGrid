using System;
using System.Collections.Generic;
using System.Linq;
using VogueGrid.Models;

namespace VogueGrid.Services
{
    /// <summary>
    /// Shared Mock Data & Session Service for VogueGrid Retail Customer Portal.
    /// Simulates database persistent state for Cart management and Order history.
    /// </summary>
    public class MockDataService
    {
        private static readonly List<CartItem> _cartItems = new List<CartItem>
        {
            new CartItem
            {
                SKU = "VG-SHIRT-M-BLU",
                ItemName = "Oxford Cotton Slim Shirt",
                Category = "Shirts",
                Color = "Blue",
                Size = "M",
                Quantity = 2,
                UnitPrice = 45.00m
            },
            new CartItem
            {
                SKU = "VG-JEANS-32-DNM",
                ItemName = "Classic Indigo Denim Trousers",
                Category = "Jeans",
                Color = "Dark Denim",
                Size = "32",
                Quantity = 1,
                UnitPrice = 75.00m
            },
            new CartItem
            {
                SKU = "VG-BLAZER-L-BLK",
                ItemName = "Tailored Italian Wool Blazer",
                Category = "Outerwear",
                Color = "Black",
                Size = "L",
                Quantity = 1,
                UnitPrice = 150.00m
            }
        };

        private static readonly List<StoreBranch> _branches = new List<StoreBranch>
        {
            new StoreBranch { BranchId = 1, BranchName = "VogueGrid Cairo Downtown Flagship", City = "Cairo", Address = "15 Talaat Harb Street, Downtown" },
            new StoreBranch { BranchId = 2, BranchName = "VogueGrid Mall of Arabia Branch", City = "Giza", Address = "26th of July Corridor, 6th of October" },
            new StoreBranch { BranchId = 3, BranchName = "VogueGrid San Stefano Grand Branch", City = "Alexandria", Address = "399 El-Gaesh Road, San Stefano" }
        };

        private static readonly List<Order> _orders = new List<Order>
        {
            new Order
            {
                OrderId = 10042,
                UserId = 5,
                CustomerName = "Sarah Ahmed",
                OrderDate = DateTime.Now.AddDays(-14),
                TotalAmount = 165.00m,
                OrderType = "Delivery",
                OrderStatus = "Delivered",
                DeliveryStreet = "45 El-Nasser Avenue",
                DeliveryCity = "Cairo",
                PaymentMethod = "Card",
                Items = new List<OrderItem>
                {
                    new OrderItem { OrderId = 10042, SKU = "VG-SHIRT-M-BLU", ItemName = "Oxford Cotton Slim Shirt", Color = "Blue", Size = "M", Quantity = 2, UnitPrice = 45.00m },
                    new OrderItem { OrderId = 10042, SKU = "VG-ACC-TIE-SILK", ItemName = "Premium Silk Patterned Tie", Color = "Burgundy", Size = "One Size", Quantity = 1, UnitPrice = 75.00m }
                }
            },
            new Order
            {
                OrderId = 10089,
                UserId = 5,
                CustomerName = "Sarah Ahmed",
                OrderDate = DateTime.Now.AddDays(-4),
                TotalAmount = 220.00m,
                OrderType = "Delivery",
                OrderStatus = "Shipped",
                DeliveryStreet = "45 El-Nasser Avenue",
                DeliveryCity = "Cairo",
                PaymentMethod = "Card",
                Items = new List<OrderItem>
                {
                    new OrderItem { OrderId = 10089, SKU = "VG-BLAZER-L-BLK", ItemName = "Tailored Italian Wool Blazer", Color = "Black", Size = "L", Quantity = 1, UnitPrice = 150.00m },
                    new OrderItem { OrderId = 10089, SKU = "VG-POLO-L-WHT", ItemName = "Pima Cotton Polo Shirt", Color = "White", Size = "L", Quantity = 1, UnitPrice = 70.00m }
                }
            },
            new Order
            {
                OrderId = 10115,
                UserId = 5,
                CustomerName = "Sarah Ahmed",
                OrderDate = DateTime.Now.AddDays(-1),
                TotalAmount = 90.00m,
                OrderType = "Store pickup",
                OrderStatus = "Pending",
                BranchId = 1,
                BranchName = "VogueGrid Cairo Downtown Flagship",
                PaymentMethod = "Cash",
                Items = new List<OrderItem>
                {
                    new OrderItem { OrderId = 10115, SKU = "VG-JEANS-32-DNM", ItemName = "Classic Indigo Denim Trousers", Color = "Dark Denim", Size = "32", Quantity = 1, UnitPrice = 75.00m },
                    new OrderItem { OrderId = 10115, SKU = "VG-SOCKS-3PK", ItemName = "Merino Wool Socks 3-Pack", Color = "Black", Size = "M", Quantity = 1, UnitPrice = 15.00m }
                }
            }
        };

        // Cart Operations
        public List<CartItem> GetCartItems() => _cartItems;

        public decimal GetCartSubtotal() => _cartItems.Sum(x => x.LineTotal);

        public void UpdateCartQuantity(string sku, int newQuantity)
        {
            var item = _cartItems.FirstOrDefault(i => i.SKU == sku);
            if (item != null)
            {
                if (newQuantity <= 0)
                {
                    _cartItems.Remove(item);
                }
                else
                {
                    item.Quantity = newQuantity;
                }
            }
        }

        public void RemoveFromCart(string sku)
        {
            _cartItems.RemoveAll(i => i.SKU == sku);
        }

        public void ClearCart()
        {
            _cartItems.Clear();
        }

        // Branch Lookup
        public List<StoreBranch> GetBranches() => _branches;

        // Order Operations
        public List<Order> GetCustomerOrders(string? statusFilter = null)
        {
            if (string.IsNullOrEmpty(statusFilter) || statusFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                return _orders.OrderByDescending(o => o.OrderDate).ToList();
            }
            return _orders.Where(o => o.OrderStatus.Equals(statusFilter, StringComparison.OrdinalIgnoreCase))
                          .OrderByDescending(o => o.OrderDate)
                          .ToList();
        }

        public Order? GetOrderById(int orderId)
        {
            return _orders.FirstOrDefault(o => o.OrderId == orderId);
        }

        public int PlaceOrder(string orderType, string? street, string? city, int? branchId, string paymentMethod)
        {
            int newOrderId = 10116 + _orders.Count;
            var newOrder = new Order
            {
                OrderId = newOrderId,
                UserId = 5,
                CustomerName = "Sarah Ahmed",
                OrderDate = DateTime.Now,
                TotalAmount = GetCartSubtotal() + (orderType == "Delivery" ? 10.00m : 0m),
                OrderType = orderType,
                OrderStatus = "Pending",
                DeliveryStreet = street,
                DeliveryCity = city,
                BranchId = branchId,
                BranchName = _branches.FirstOrDefault(b => b.BranchId == branchId)?.BranchName,
                PaymentMethod = paymentMethod,
                Items = _cartItems.Select(ci => new OrderItem
                {
                    OrderId = newOrderId,
                    SKU = ci.SKU,
                    ItemName = ci.ItemName,
                    Color = ci.Color,
                    Size = ci.Size,
                    Quantity = ci.Quantity,
                    UnitPrice = ci.UnitPrice
                }).ToList()
            };

            _orders.Insert(0, newOrder);
            ClearCart();
            return newOrderId;
        }
    }
}
