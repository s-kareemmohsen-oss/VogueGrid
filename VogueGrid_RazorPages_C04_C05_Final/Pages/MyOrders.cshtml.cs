using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VogueGrid.Models;
using VogueGrid.Services;

namespace VogueGrid.Pages
{
    public class MyOrdersModel : PageModel
    {
        private readonly MockDataService _dataService;

        public MyOrdersModel()
        {
            _dataService = new MockDataService();
        }

        public List<Order> Orders { get; set; } = new List<Order>();
        public string StatusFilter { get; set; } = "All";
        public string? SuccessMessage { get; set; }
        public int? HighlightOrderId { get; set; }

        public void OnGet(string status = "All", int? orderId = null)
        {
            StatusFilter = string.IsNullOrEmpty(status) ? "All" : status;
            Orders = _dataService.GetOrders(StatusFilter);

            if (orderId.HasValue)
            {
                HighlightOrderId = orderId.Value;
                SuccessMessage = $"Order #VG-{orderId.Value} has been placed successfully!";
            }
        }
    }
}
