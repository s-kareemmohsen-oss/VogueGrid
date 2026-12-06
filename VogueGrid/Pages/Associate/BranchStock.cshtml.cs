using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VogueGrid.Pages.Associate;

public class BranchStockModel : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }
    [BindProperty(SupportsGet = true)] public string? Variant { get; set; }
    [BindProperty(SupportsGet = true)] public string? Size { get; set; }
    [BindProperty(SupportsGet = true)] public string? Color { get; set; }

    public BranchInfo Branch => AssociateData.Branch;
    public List<VariantStock> Rows { get; private set; } = new();

    // Dropdown sources (built from the branch's stock)
    public List<string> Categories => AssociateData.Stock.Select(s => s.Category).Distinct().OrderBy(x => x).ToList();
    public List<VariantStock> Variants => AssociateData.Stock.ToList();
    public List<string> Sizes => AssociateData.Stock.Select(s => s.Size).Distinct().OrderBy(x => x).ToList();
    public List<string> Colors => AssociateData.Stock.Select(s => s.Color).Distinct().OrderBy(x => x).ToList();

    // Read-only page: sales associates can view stock but not edit it (admin only).
    public void OnGet()
    {
        var q = AssociateData.Stock.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(Category)) q = q.Where(s => s.Category == Category);
        if (!string.IsNullOrWhiteSpace(Variant)) q = q.Where(s => s.Sku == Variant);
        if (!string.IsNullOrWhiteSpace(Size)) q = q.Where(s => s.Size == Size);
        if (!string.IsNullOrWhiteSpace(Color)) q = q.Where(s => s.Color == Color);
        Rows = q.ToList();
    }
}
