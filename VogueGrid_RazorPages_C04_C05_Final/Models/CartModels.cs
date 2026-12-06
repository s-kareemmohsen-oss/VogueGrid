using System;
using System.Collections.Generic;

namespace VogueGrid.Models
{
    // Cart line item model mapped to CART_ITEM + PRODUCT_VARIANT + CLOTHING_ITEM
    public class CartItem
    {
        public string SKU { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }

        // Calculated property for line item total
        public decimal LineTotal => UnitPrice * Quantity;
    }

    // Physical Store Branch model mapped to STORE_BRANCH
    public class StoreBranch
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
    }

    // Individual item inside a placed customer order mapped to ORDER_ITEM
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

    // Customer order model mapped to CUSTOMER_ORDER + PAYMENT
    public class Order
    {
        public int OrderId { get; set; }
        public int UserId { get; set; } = 5;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string OrderType { get; set; } = "Delivery"; // "Delivery" or "Store pickup"
        public string OrderStatus { get; set; } = "Pending"; // "Pending", "Shipped", "Delivered", "Cancelled"
        public string? DeliveryStreet { get; set; }
        public string? DeliveryCity { get; set; }
        public int? BranchId { get; set; }
        public string? BranchName { get; set; }
        public string PaymentMethod { get; set; } = "Card"; // "Card" or "Cash"
        public List<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}
