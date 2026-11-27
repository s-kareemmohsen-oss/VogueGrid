using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VogueGrid.Pages.Associate
{
    public class ReturnsQueueModel : PageModel
    {
        public class ReturnRequestRow
        {
            public int Return_ID { get; set; }
            public int Order_ID { get; set; }
            public string CustomerName { get; set; } = string.Empty;
            public string SKU { get; set; } = string.Empty;
            public string Request_Type { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public string Reason { get; set; } = string.Empty;
            public DateTime Request_Date { get; set; }
            public string Request_Status { get; set; } = "Pending";
        }

        public string AssignedBranch { get; set; } = "Branch 01 — Cairo Flagship";
        public string? ActionMessage { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? StatusFilter { get; set; }

        public List<ReturnRequestRow> Requests { get; set; } = new();

        public void OnGet()
        {
            LoadMockRequests();
        }

        public IActionResult OnPostApprove(int returnId, string sku, int qty, string requestType, string? replacementSku)
        {
            LoadMockRequests();
            var req = Requests.FirstOrDefault(r => r.Return_ID == returnId);
            if (req != null) req.Request_Status = "Approved";

            //S03-2 (UPDATE Return_Exchange), S03-3 (Restock ReturnedSKU), and S03-4 (Deduct ReplacementSKU if Exchange)
            ActionMessage = requestType == "Exchange"
                ? $"Request #{returnId} Approved: Restocked +{qty} of {sku} and deducted -{qty} of {replacementSku ?? "Replacement SKU"}."
                : $"Request #{returnId} Approved: Restocked +{qty} of {sku} at {AssignedBranch}.";
            return Page();
        }

        public IActionResult OnPostReject(int returnId)
        {
            LoadMockRequests();
            var req = Requests.FirstOrDefault(r => r.Return_ID == returnId);
            if (req != null) req.Request_Status = "Rejected";

            // S03-2 (UPDATE Return_Exchange SET Request_Status = 'Rejected')
            ActionMessage = $"Request #{returnId} marked as Rejected.";
            return Page();
        }

        public IActionResult OnPostDelete(int returnId)
        {
            LoadMockRequests();
            Requests.RemoveAll(r => r.Return_ID == returnId && r.Request_Status == "Pending");

            // S03-5 (DELETE FROM Return_Exchange WHERE Return_ID = @ReturnID AND Request_Status = 'Pending')
            ActionMessage = $"Pending request #{returnId} deleted from queue.";
            return Page();
        }

        private void LoadMockRequests()
        {
            var all = new List<ReturnRequestRow>
            {
                new() { Return_ID = 301, Order_ID = 1014, CustomerName = "Sara Ahmed", SKU = "SKU-001", Request_Type = "Exchange", Quantity = 1, Reason = "Size M is tight, need Size L", Request_Date = DateTime.Now.AddHours(-3), Request_Status = "Pending" },
                new() { Return_ID = 302, Order_ID = 1009, CustomerName = "Omar Hassan", SKU = "SKU-014", Request_Type = "Return", Quantity = 2, Reason = "Color differs from photo", Request_Date = DateTime.Now.AddDays(-1), Request_Status = "Pending" },
                new() { Return_ID = 303, Order_ID = 1002, CustomerName = "Nour Adel", SKU = "SKU-007", Request_Type = "Return", Quantity = 1, Reason = "Defective zipper", Request_Date = DateTime.Now.AddDays(-2), Request_Status = "Approved" },
                new() { Return_ID = 304, Order_ID = 998, CustomerName = "Youssef Tarek", SKU = "SKU-021", Request_Type = "Exchange", Quantity = 1, Reason = "Tag removed / worn", Request_Date = DateTime.Now.AddDays(-3), Request_Status = "Rejected" }
            };

            Requests = string.IsNullOrEmpty(StatusFilter)
                ? all
                : all.Where(r => r.Request_Status == StatusFilter).ToList();
        }
    }
}
