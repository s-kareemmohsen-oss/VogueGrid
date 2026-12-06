# VogueGrid Retail - Razor Pages (Screens C04 & C05 - Glassmorphism Theme v3)

This package contains the complete C# ASP.NET Core Razor Pages solution for the VogueGrid Customer Shopping workflow (Screens C04: Cart & Checkout and C05: My Orders & Tracking).

## Dark Glassmorphism Visual Theme (v3)
* Designed based on `Screenshot_2026-12-06_230528.png`.
* Radial dark gradient background (`#172128` / `#0f161b`).
* Translucent glassmorphism cards with backdrop blur (`backdrop-filter: blur(20px)`).
* Solid white pill action buttons (`btn-pill-white`) and outline pill navigation links.
* Styled status pills (`badge-status-pending`, `badge-status-shipped`, `badge-status-delivered`, `badge-status-cancelled`).
* Styled SKU monospace pill badges (`sku-pill`).

## Pure Server-Side Technique (Zero JavaScript)
* **No `<script>` tags or client-side JS.**
* All state toggles (Fulfillment Method, Payment Method, Quantity updates, Item deletions, Order placement, Status filtering) use ASP.NET Core Razor Pages postbacks (`asp-page-handler`) and C# server-side model state evaluation.

## Project Structure
```text
VogueGrid/
├── Models/
│   └── CartModels.cs          # Data models (CartItem, Order, OrderItem, StoreBranch)
├── Services/
│   └── MockDataService.cs     # In-memory mock session service
└── Pages/
    ├── Shared/
    │   └── _Layout.cshtml     # Main Layout with Dark Glassmorphism CSS
    ├── _ViewImports.cshtml
    ├── _ViewStart.cshtml
    ├── Checkout.cshtml        # Screen C04: Cart & Checkout View
    ├── Checkout.cshtml.cs     # Screen C04: C# PageModel
    ├── MyOrders.cshtml        # Screen C05: My Orders & Tracking View
    └── MyOrders.cshtml.cs     # Screen C05: C# PageModel
```

## How to Run in Visual Studio / .NET CLI
1. Place the files in your ASP.NET Core Web App (`.NET 6` or `.NET 8`) project.
2. Run `dotnet run` in your terminal.
3. Open `https://localhost:7000/Checkout` in your browser.
