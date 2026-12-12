using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VogueGrid.Pages.Customer
{
    public class MyOrdersModel : PageModel
    {
        public List<OrderSummaryViewModel> CustomerOrders { get; set; } = new List<OrderSummaryViewModel>();
        public int? SelectedOrderId { get; set; }
        public OrderSummaryViewModel? SelectedOrder { get; set; }
        public List<OrderItemDetailViewModel> SelectedOrderItems { get; set; } = new List<OrderItemDetailViewModel>();
        public PaymentDetailViewModel? SelectedPayment { get; set; }
        public List<ReturnRequestViewModel> ReturnRequests { get; set; } = new List<ReturnRequestViewModel>();

        [BindProperty]
        public ReturnInputModel ReturnInput { get; set; } = new ReturnInputModel();

        // In-memory mock store so submitted returns persist during the session without a DB
        private static readonly List<ReturnRequestViewModel> _mockReturns = new List<ReturnRequestViewModel>
        {
            new ReturnRequestViewModel
            {
                ReturnId = 504,
                OrderId = 1038,
                SKU = "SKU-001",
                RequestType = "Exchange",
                RequestStatus = "Under Review",
                RequestDate = DateTime.Now.AddDays(-1),
                Reason = "Size M is slightly tight around the shoulders; requesting Size L (SKU-002)."
            },
            new ReturnRequestViewModel
            {
                ReturnId = 499,
                OrderId = 1029,
                SKU = "SKU-007",
                RequestType = "Return",
                RequestStatus = "Approved",
                RequestDate = DateTime.Now.AddDays(-9),
                Reason = "Color shade differed from studio preview."
            }
        };

        public class OrderSummaryViewModel
        {
            public int OrderId { get; set; }
            public DateTime OrderDate { get; set; }
            public decimal TotalAmount { get; set; }
            public string OrderType { get; set; } = string.Empty;
            public string OrderStatus { get; set; } = string.Empty;
            public int? FulfillingBranchId { get; set; }
            public string? AddressStreet { get; set; }
            public string? AddressCity { get; set; }
        }

        public class OrderItemDetailViewModel
        {
            public string SKU { get; set; } = string.Empty;
            public string ItemName { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public string Size { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal LineTotal => Quantity * UnitPrice;
        }

        public class PaymentDetailViewModel
        {
            public int PaymentId { get; set; }
            public DateTime PaymentDate { get; set; }
            public decimal AmountPaid { get; set; }
            public string PaymentMethod { get; set; } = string.Empty;
            public string PaymentStatus { get; set; } = string.Empty;
        }

        public class ReturnRequestViewModel
        {
            public int ReturnId { get; set; }
            public int OrderId { get; set; }
            public string SKU { get; set; } = string.Empty;
            public string RequestType { get; set; } = string.Empty;
            public string RequestStatus { get; set; } = string.Empty;
            public DateTime RequestDate { get; set; }
            public string Reason { get; set; } = string.Empty;
        }

        public class ReturnInputModel
        {
            [Required]
            public string SKU { get; set; } = string.Empty;

            [Required]
            public string RequestType { get; set; } = "Return";

            [Required]
            [Range(1, 10)]
            public int Quantity { get; set; } = 1;

            [Required]
            public string Reason { get; set; } = string.Empty;

            public string? RequestedSKU { get; set; }
        }

        public IActionResult OnGet(int? selectedOrderId)
        {
            LoadMockData(selectedOrderId);
            return Page();
        }

        public IActionResult OnPostSubmitReturn(int orderId)
        {
            if (!ModelState.IsValid)
            {
                LoadMockData(orderId);
                return Page();
            }

            int nextId = _mockReturns.Any() ? _mockReturns.Max(r => r.ReturnId) + 1 : 505;
            _mockReturns.Insert(0, new ReturnRequestViewModel
            {
                ReturnId = nextId,
                OrderId = orderId,
                SKU = ReturnInput.SKU,
                RequestType = ReturnInput.RequestType,
                RequestStatus = "Under Review",
                RequestDate = DateTime.Now,
                Reason = ReturnInput.Reason
            });

            TempData["SuccessMessage"] = $"Mock return/exchange request #REQ-{nextId} submitted (no database connected).";
            return RedirectToPage(new { selectedOrderId = orderId });
        }

        private void LoadMockData(int? selectedOrderId)
        {
            CustomerOrders = new List<OrderSummaryViewModel>
            {
                new OrderSummaryViewModel
                {
                    OrderId = 1042,
                    OrderDate = DateTime.Now.AddHours(-5),
                    TotalAmount = 245.00m,
                    OrderType = "Home Delivery",
                    OrderStatus = "Processing",
                    AddressStreet = "14 Zamalek Nile View St",
                    AddressCity = "Cairo"
                },
                new OrderSummaryViewModel
                {
                    OrderId = 1038,
                    OrderDate = DateTime.Now.AddDays(-4),
                    TotalAmount = 160.00m,
                    OrderType = "Store Pickup",
                    OrderStatus = "Delivered",
                    FulfillingBranchId = 1
                },
                new OrderSummaryViewModel
                {
                    OrderId = 1029,
                    OrderDate = DateTime.Now.AddDays(-14),
                    TotalAmount = 310.50m,
                    OrderType = "Home Delivery",
                    OrderStatus = "Delivered",
                    AddressStreet = "22 Smart Village Blvd",
                    AddressCity = "6th of October"
                }
            };

            SelectedOrderId = selectedOrderId ?? CustomerOrders.First().OrderId;
            SelectedOrder = CustomerOrders.FirstOrDefault(o => o.OrderId == SelectedOrderId.Value) ?? CustomerOrders.First();

            if (SelectedOrder.OrderId == 1042)
            {
                SelectedOrderItems = new List<OrderItemDetailViewModel>
                {
                    new OrderItemDetailViewModel { SKU = "SKU-004", ItemName = "Structured Wool Overcoat", Color = "Charcoal", Size = "L", Quantity = 1, UnitPrice = 185.00m },
                    new OrderItemDetailViewModel { SKU = "SKU-011", ItemName = "Ribbed Merino Turtleneck", Color = "Sand", Size = "M", Quantity = 1, UnitPrice = 60.00m }
                };
                SelectedPayment = new PaymentDetailViewModel
                {
                    PaymentId = 881,
                    PaymentDate = SelectedOrder.OrderDate,
                    AmountPaid = 245.00m,
                    PaymentMethod = "Credit Card",
                    PaymentStatus = "Settled"
                };
            }
            else if (SelectedOrder.OrderId == 1038)
            {
                SelectedOrderItems = new List<OrderItemDetailViewModel>
                {
                    new OrderItemDetailViewModel { SKU = "SKU-001", ItemName = "Item 01 — Tailored Overshirt", Color = "Gray", Size = "M", Quantity = 2, UnitPrice = 80.00m }
                };
                SelectedPayment = new PaymentDetailViewModel
                {
                    PaymentId = 874,
                    PaymentDate = SelectedOrder.OrderDate,
                    AmountPaid = 160.00m,
                    PaymentMethod = "Apple Pay",
                    PaymentStatus = "Settled"
                };
            }
            else
            {
                SelectedOrderItems = new List<OrderItemDetailViewModel>
                {
                    new OrderItemDetailViewModel { SKU = "SKU-007", ItemName = "Pleated Linen Trousers", Color = "Olive", Size = "32", Quantity = 2, UnitPrice = 110.25m },
                    new OrderItemDetailViewModel { SKU = "SKU-015", ItemName = "Minimalist Leather Belt", Color = "Espresso", Size = "M", Quantity = 1, UnitPrice = 90.00m }
                };
                SelectedPayment = new PaymentDetailViewModel
                {
                    PaymentId = 860,
                    PaymentDate = SelectedOrder.OrderDate,
                    AmountPaid = 310.50m,
                    PaymentMethod = "Cash on Delivery",
                    PaymentStatus = "Settled"
                };
            }

            ReturnRequests = _mockReturns.ToList();
        }
    }
}