using System;
using System.Collections.Generic;

namespace VogueGrid.Models
{
    /// <summary>
    /// Represents an active line item in the customer's shopping cart.
    /// Maps to database schema: CART_ITEM + PRODUCT_VARIANT + CLOTHING_ITEM
    /// </summary>
    public class CartItem
    {
        public string SKU { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal => Quantity * UnitPrice;
    }

    /// <summary>
    /// Represents a physical store branch for in-store pickup.
    /// Maps to database schema: STORE_BRANCH
    /// </summary>
    public class StoreBranch
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents an itemized product line inside a finalized customer order.
    /// Maps to database schema: ORDER_ITEM
    /// </summary>
    public class OrderItem
    {
        public int OrderId { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal => Quantity * UnitPrice;
    }

    /// <summary>
    /// Represents a completed or ongoing customer order transaction.
    /// Maps to database schema: CUSTOMER_ORDER + PAYMENT
    /// </summary>
    public class Order
    {
        public int OrderId { get; set; }
        public int UserId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string OrderType { get; set; } = "Delivery"; // "Delivery" or "Store pickup"
        public string OrderStatus { get; set; } = "Pending"; // "Pending", "Processing", "Shipped", "Delivered", "Cancelled"
        public string? DeliveryStreet { get; set; }
        public string? DeliveryCity { get; set; }
        public int? BranchId { get; set; }
        public string? BranchName { get; set; }
        public string PaymentMethod { get; set; } = "Card"; // "Card" or "Cash"
        public List<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}
