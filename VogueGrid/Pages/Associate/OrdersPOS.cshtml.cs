using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VogueGrid.Pages.Associate;

public class OrdersPOSModel : PageModel
{
    // ---- Orders list filters (GET) ----
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? StatusFilter { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? DateFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? SelectedOrderId { get; set; }

    // ---- Selected order status update ----
    [BindProperty] public string? NewStatus { get; set; }

    // ---- Walk-in order form (POST) ----
    [BindProperty] public string? CustomerLookup { get; set; }
    [BindProperty] public string? SelectedCustomer { get; set; }
    [BindProperty] public string? FirstName { get; set; }
    [BindProperty] public string? LastName { get; set; }
    [BindProperty] public string? Phone { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? VariantSearch { get; set; }
    [BindProperty] public string? SelectedSku { get; set; }
    [BindProperty] public int? Quantity { get; set; }
    [BindProperty] public string PaymentMethod { get; set; } = "Cash";
    [BindProperty] public string? DraftJson { get; set; }

    public List<OrderRecord> Orders { get; private set; } = new();
    public OrderRecord? SelectedOrder { get; private set; }
    public List<OrderLine> Draft { get; private set; } = new();
    public List<VariantStock> VariantOptions { get; private set; } = new();
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    public BranchInfo Branch => AssociateData.Branch;
    public string AssociateName => AssociateData.AssociateName;
    public decimal DraftTotal => Draft.Sum(l => l.Total);

    // Summary cards
    public int BranchOrderCount => AssociateData.Orders.Count;
    public int ProcessingCount => AssociateData.Orders.Count(o => o.Status == "Processing");
    public int OpenReturnCount => 1; // TODO: connect to returns queue (S03)
    public int LowStockCount => AssociateData.Stock.Count(s => s.IsLow);

    public IEnumerable<SelectListItem> StatusOptions =>
        AssociateData.OrderStatuses.Select(s => new SelectListItem(s, s));
    public IEnumerable<SelectListItem> PaymentOptions =>
        AssociateData.PaymentMethods.Select(s => new SelectListItem(s, s));

    public void OnGet()
    {
        Load();
    }

    // ---------- Selected order ----------
    public IActionResult OnPostUpdateStatus()
    {
        var order = AssociateData.Orders.FirstOrDefault(o => o.OrderId == SelectedOrderId);
        if (order == null || string.IsNullOrWhiteSpace(NewStatus) ||
            !AssociateData.OrderStatuses.Contains(NewStatus))
        {
            Error = "Select an order and a valid status first.";
        }
        else
        {
            order.Status = NewStatus;
            Message = $"{order.OrderId} status updated to {NewStatus}.";
        }
        Load();
        return Page();
    }

    // ---------- Customer ----------
    public IActionResult OnPostFindCustomer()
    {
        if (string.IsNullOrWhiteSpace(CustomerLookup))
            Error = "Enter a username, email or phone to look up.";
        else
        {
            // TODO: replace with real customer lookup
            SelectedCustomer = CustomerLookup.Trim();
            Message = $"Customer selected: {SelectedCustomer}.";
        }
        return Reload();
    }

    public IActionResult OnPostUseGuest()
    {
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName))
            Error = "First name and last name are required for a guest customer.";
        else
        {
            SelectedCustomer = $"Guest: {FirstName.Trim()} {LastName.Trim()}";
            Message = "Guest customer set.";
        }
        return Reload();
    }

    // ---------- Variants ----------
    public IActionResult OnPostSearchVariants()
    {
        if (VariantOptions.Count == 0 && string.IsNullOrWhiteSpace(VariantSearch))
            Error = "Enter an item name or SKU to search.";
        return Reload();
    }

    public IActionResult OnPostAddLine()
    {
        var stock = AssociateData.Stock.FirstOrDefault(s => s.Sku == SelectedSku);
        if (stock == null) Error = "Select a variant first.";
        else if (Quantity is null or < 1) Error = "Quantity must be at least 1.";
        else
        {
            var existing = ReadDraft();
            var already = existing.Where(l => l.Sku == stock.Sku).Sum(l => l.Quantity);
            if (already + Quantity > stock.Quantity)
                Error = $"Only {stock.Quantity} units available at {Branch.Name}.";
            else
            {
                var line = existing.FirstOrDefault(l => l.Sku == stock.Sku);
                if (line != null) line.Quantity += Quantity.Value;
                else existing.Add(new OrderLine
                {
                    Sku = stock.Sku,
                    ItemName = stock.ItemName,
                    Variant = $"{stock.Color} / {stock.Size}",
                    Quantity = Quantity.Value,
                    UnitPrice = stock.UnitPrice
                });
                DraftJson = JsonSerializer.Serialize(existing);
                Quantity = null;
            }
        }
        return Reload();
    }

    public IActionResult OnPostRemoveLine(int index)
    {
        var existing = ReadDraft();
        if (index >= 0 && index < existing.Count) existing.RemoveAt(index);
        DraftJson = JsonSerializer.Serialize(existing);
        return Reload();
    }

    // ---------- Order ----------
    public IActionResult OnPostCreateOrder()
    {
        var lines = ReadDraft();
        if (string.IsNullOrWhiteSpace(SelectedCustomer))
            Error = "Select a customer or use a guest customer.";
        else if (lines.Count == 0)
            Error = "Add at least one order line.";
        else
        {
            var order = new OrderRecord
            {
                OrderId = AssociateData.NextOrderId(),
                Customer = SelectedCustomer!,
                Type = "Walk-in",
                Date = DateTime.Today,
                Status = "Processing",
                Fulfillment = $"Walk-in / {Branch.Name}",
                PaymentSummary = $"{PaymentMethod} / Paid (recorded)",
                Lines = lines
            };
            // Reduce branch stock
            foreach (var l in lines)
            {
                var i = AssociateData.Stock.FindIndex(s => s.Sku == l.Sku);
                if (i >= 0)
                    AssociateData.Stock[i] = AssociateData.Stock[i] with
                    { Quantity = Math.Max(0, AssociateData.Stock[i].Quantity - l.Quantity) };
            }
            AssociateData.Orders.Insert(0, order);
            SelectedOrderId = order.OrderId;
            Message = $"{order.OrderId} created and stock updated.";
            ResetForm();
            Load();
            return Page();
        }
        return Reload();
    }

    public IActionResult OnPostCancelOrder()
    {
        ResetForm();
        Message = "Walk-in order cancelled.";
        Load();
        return Page();
    }

    // ---------- helpers ----------
    private IActionResult Reload()
    {
        ModelState.Clear(); // so re-rendered inputs show updated bound values
        Load();
        return Page();
    }

    private void ResetForm()
    {
        ModelState.Clear();
        CustomerLookup = SelectedCustomer = FirstName = LastName = Phone = Email = null;
        VariantSearch = SelectedSku = DraftJson = null;
        Quantity = null;
        PaymentMethod = "Cash";
    }

    private List<OrderLine> ReadDraft()
    {
        if (string.IsNullOrWhiteSpace(DraftJson)) return new();
        try { return JsonSerializer.Deserialize<List<OrderLine>>(DraftJson) ?? new(); }
        catch (JsonException) { return new(); }
    }

    private void Load()
    {
        var q = AssociateData.Orders.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(o => o.OrderId.Contains(Search.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(StatusFilter))
            q = q.Where(o => o.Status == StatusFilter);
        if (DateFilter.HasValue)
            q = q.Where(o => o.Date.Date == DateFilter.Value.Date);
        Orders = q.ToList();

        SelectedOrder = AssociateData.Orders.FirstOrDefault(o => o.OrderId == SelectedOrderId)
                        ?? Orders.FirstOrDefault();
        SelectedOrderId = SelectedOrder?.OrderId;

        Draft = ReadDraft();

        var vs = VariantSearch?.Trim();
        VariantOptions = AssociateData.Stock
            .Where(s => string.IsNullOrEmpty(vs) ||
                        s.Sku.Contains(vs, StringComparison.OrdinalIgnoreCase) ||
                        s.ItemName.Contains(vs, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
