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
        
        [BindProperty(SupportsGet = true)]
        public string StatusFilter { get; set; } = "All";

        [BindProperty(SupportsGet = true)]
        public int? HighlightOrderId { get; set; }

        public string SuccessMessage { get; set; } = string.Empty;

        public void OnGet(string? status, int? orderId)
        {
            if (!string.IsNullOrEmpty(status))
            {
                StatusFilter = status;
            }

            if (orderId.HasValue)
            {
                HighlightOrderId = orderId;
                SuccessMessage = $"Order #VG-{orderId.Value} has been successfully placed!";
            }

            Orders = _dataService.GetCustomerOrders(StatusFilter);
        }
    }
}
