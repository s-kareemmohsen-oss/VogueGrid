# VogueGrid Retail Database Architecture - Razor Pages (C04 & C05)

This package contains the **ASP.NET Core Razor Pages** implementation and shared mock data service for the customer shopping workflow screens **C04 (Cart & Checkout)** and **C05 (My Orders & Tracking)** for the **VogueGrid Retail Database Architecture** project (CIE 206).

---

## 📁 Included Files & Folder Structure

```
VogueGrid/
├── Models/
│   └── CartModels.cs          # Models mapping to CART_ITEM, CUSTOMER_ORDER, ORDER_ITEM, PAYMENT, STORE_BRANCH
├── Services/
│   └── MockDataService.cs     # Shared Session & Mock Data Service pre-seeded with products, branches & order history
├── Pages/
│   ├── Checkout.cshtml        # C04 - Shopping Cart line items, quantity update, fulfillment & checkout UI
│   ├── Checkout.cshtml.cs     # C04 PageModel handling GET/POST cart state and order placement
│   ├── MyOrders.cshtml        # C05 - Order history, status filter tabs, line item details & tracking stepper UI
│   └── MyOrders.cshtml.cs     # C05 PageModel handling order history lookup and filtering
└── README.md                  # Project overview and GitHub integration guide
```

---

## 🗄️ Mapping to Database Schema & Views

1. **Screen C04: Checkout.cshtml (Cart & Checkout)**
   - **Line Items List:** Queries `CART_ITEM JOIN PRODUCT_VARIANT JOIN CLOTHING_ITEM` to compute item unit prices and line totals (`Quantity * Base_Price`).
   - **Cart State Manipulation:** `OnPostUpdateQuantity()` and `OnPostRemoveItem()` handle cart modifications.
   - **Branch Selection:** Populates `STORE_BRANCH` physical stores for in-store pickup options.
   - **Order Creation Sequence (`OnPostPlaceOrder`):**
     1. Inserts main `CUSTOMER_ORDER` record (`Order_Type`, `Order_Status`, `Delivery_Street`, `Delivery_City`, `Branch_ID`).
     2. Inserts weak entity `ORDER_ITEM` lines (freezing historical `Unit_Price`).
     3. Inserts `PAYMENT` record (`Payment_Method`, `Amount_Paid`, `Payment_Date`).
     4. Decrements `STOCKS.Quantity_In_Stock`.
     5. Clears active `CART_ITEM` records.

2. **Screen C05: MyOrders.cshtml (My Orders & Tracking)**
   - **Order List & Filtering:** Queries `CUSTOMER_ORDER` filtered by `Order_Status` (`All`, `Pending`, `Shipped`, `Delivered`, `Cancelled`).
   - **Line Item Detail:** Displays itemized `ORDER_ITEM` lines per order.
   - **Tracking Stepper:** Visual step-by-step progress tracking for shipment status.

---

## 🚀 How to Add to your ASP.NET Core Project

1. Copy the `Models/` folder into your C# ASP.NET Core project root directory.
2. Copy the `Services/` folder into your C# ASP.NET Core project root directory.
3. In `Program.cs`, register `MockDataService`:
   ```csharp
   builder.Services.AddSingleton<VogueGrid.Services.MockDataService>();
   ```
4. Copy `Checkout.cshtml`, `Checkout.cshtml.cs`, `MyOrders.cshtml`, and `MyOrders.cshtml.cs` into your project's `Pages/` directory.
5. Run the project (`dotnet run`) and navigate to `/Checkout` or `/MyOrders`.

---

## 📤 How to Upload to GitHub

Refer to the detailed step-by-step guide provided in the assistant conversation turn or follow standard Git commands:

```bash
git add Models/ Services/ Pages/
git commit -m "Add C04 Checkout and C05 MyOrders Razor Pages with Mock Data Service"
git push origin main
```
