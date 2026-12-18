using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace VogueGrid.Pages.Associate;

public class OrdersPOSModel : PageModel
{
    private readonly string _connectionString;

    public OrdersPOSModel(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
    }

    private static readonly string[] OrderStatuses =
    {
        "Pending", "Processing", "Shipped", "Delivered", "Cancelled"
    };

    private static readonly string[] OrderTypes =
    {
        "In-Store", "Online"
    };

    private static readonly string[] PaymentMethods =
    {
        "Cash",
        "Cash on Delivery",
        "Visa",
        "Mastercard",
        "Meeza",
        "Vodafone Cash",
        "Orange Cash",
        "e& Cash",
        "WE Pay",
        "InstaPay",
        "Bank Transfer",
        "Fawry",
        "Apple Pay",
        "Buy Now Pay Later"
    };

    public class BranchInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
    }

    public class OrderSummaryRow
    {
        public int OrderId { get; set; }
        public string Customer { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }

    public class OrderLineRow
    {
        public string Sku { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Variant { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total => Quantity * UnitPrice;
    }

    public class OrderDetailRow
    {
        public int OrderId { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public string Fulfillment { get; set; } = string.Empty;
        public string PaymentSummary { get; set; } = string.Empty;
        public List<OrderLineRow> Lines { get; set; } = new();
    }

    public class VariantOptionRow
    {
        public string Sku { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int AvailableQty { get; set; }
        public string Label => $"{Sku} · {ItemName} ({Color} / {Size}) · {UnitPrice:C2} · {AvailableQty} in stock";
    }

    // ---- Orders list filters (GET) ----
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? StatusFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? TypeFilter { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? DateFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int? SelectedOrderId { get; set; }

    // ---- Selected order status update ----
    [BindProperty] public string? NewStatus { get; set; }

    // ---- Walk-in / in-store order form (POST) ----
    [BindProperty] public string? CustomerLookup { get; set; }
    [BindProperty] public int? SelectedCustomerId { get; set; }
    [BindProperty] public bool IsGuestCustomer { get; set; }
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

    [TempData] public string? FlashMessage { get; set; }
    [TempData] public string? FlashError { get; set; }

    public string? Message { get; private set; }
    public string? Error { get; private set; }

    public BranchInfo Branch { get; private set; } = new();
    public string AssociateName { get; private set; } = string.Empty;

    public int BranchOrderCount { get; private set; }
    public int ProcessingCount { get; private set; }
    public int OpenReturnCount { get; private set; }
    public int LowStockCount { get; private set; }

    public List<OrderSummaryRow> Orders { get; private set; } = new();
    public OrderDetailRow? SelectedOrder { get; private set; }
    public List<OrderLineRow> Draft { get; private set; } = new();
    public List<VariantOptionRow> VariantOptions { get; private set; } = new();
    public decimal DraftTotal => Draft.Sum(l => l.Total);

    public IEnumerable<SelectListItem> StatusOptions =>
        OrderStatuses.Select(s => new SelectListItem(s, s));
    public IEnumerable<SelectListItem> TypeOptions =>
        OrderTypes.Select(t => new SelectListItem(t, t));
    public IEnumerable<SelectListItem> PaymentOptions =>
        PaymentMethods.Select(p => new SelectListItem(p, p));

    private bool TryGetSessionContext(out int branchId, out int associateId)
    {
        branchId = 0;
        associateId = 0;

        if (!string.Equals(HttpContext.Session.GetString("UserRole"), "Associate", StringComparison.OrdinalIgnoreCase))
            return false;

        var bId = HttpContext.Session.GetInt32("BranchID");
        var aId = HttpContext.Session.GetInt32("AccountID");
        if (bId == null || aId == null)
            return false;

        branchId = bId.Value;
        associateId = aId.Value;
        return true;
    }

    public IActionResult OnGet()
    {
        if (!TryGetSessionContext(out int branchId, out int associateId))
            return RedirectToPage("/Index");

        Message = FlashMessage;
        Error = FlashError;

        Load(branchId, associateId);
        return Page();
    }

    // ---------- Selected order status update ----------
    public IActionResult OnPostUpdateStatus()
    {
        if (!TryGetSessionContext(out int branchId, out int associateId))
            return RedirectToPage("/Index");

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            FlashError = "Database connection string 'DefaultConnection' is missing in appsettings.json.";
            return RedirectToCurrentFilters();
        }

        if (SelectedOrderId == null || string.IsNullOrWhiteSpace(NewStatus) || !OrderStatuses.Contains(NewStatus))
        {
            FlashError = "Select an order and a valid status first.";
            return RedirectToCurrentFilters();
        }

        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            const string sql = @"
                UPDATE Customer_Order
                SET Order_Status = @NewStatus,
                    Sales_Associate_ID = @AssociateID
                WHERE Order_ID = @OrderID
                  AND Branch_ID = @BranchID;";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@NewStatus", NewStatus);
            cmd.Parameters.AddWithValue("@AssociateID", associateId);
            cmd.Parameters.AddWithValue("@OrderID", SelectedOrderId.Value);
            cmd.Parameters.AddWithValue("@BranchID", branchId);

            int rows = cmd.ExecuteNonQuery();
            if (rows == 0)
                FlashError = $"Order #{SelectedOrderId} was not found for your branch.";
            else
                FlashMessage = $"Order #{SelectedOrderId} status updated to {NewStatus}.";
        }
        catch (SqlException ex)
        {
            FlashError = $"Database error while updating order status: {ex.Message}";
        }

        return RedirectToCurrentFilters();
    }

    // ---------- Customer lookup ----------
    public IActionResult OnPostFindCustomer()
    {
        if (!TryGetSessionContext(out int branchId, out int associateId))
            return RedirectToPage("/Index");

        if (string.IsNullOrWhiteSpace(CustomerLookup))
        {
            Error = "Enter a username, email, or phone number to look up.";
            return Reload(branchId, associateId);
        }

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            Error = "Database connection string 'DefaultConnection' is missing in appsettings.json.";
            return Reload(branchId, associateId);
        }

        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            const string sql = @"
                SELECT
                    A.Account_ID,
                    A.First_Name,
                    A.Last_Name,
                    A.Username,
                    A.Email,
                    A.Phone_Number
                FROM Account A
                JOIN Customer C ON A.Account_ID = C.Account_ID
                WHERE A.Phone_Number = @CustomerLookup
                   OR A.Email = @CustomerLookup
                   OR A.Username = @CustomerLookup;";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@CustomerLookup", CustomerLookup.Trim());

            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                int accountId = r.GetInt32(0);
                string firstName = r.GetString(1);
                string lastName = r.IsDBNull(2) ? "" : r.GetString(2);
                string username = r.GetString(3);

                SelectedCustomerId = accountId;
                IsGuestCustomer = false;
                SelectedCustomer = $"{firstName} {lastName}".Trim() + $" ({username})";
                Message = $"Customer selected: {SelectedCustomer}.";
            }
            else
            {
                SelectedCustomerId = null;
                IsGuestCustomer = false;
                SelectedCustomer = null;
                Error = $"No customer found matching '{CustomerLookup.Trim()}'.";
            }
        }
        catch (SqlException ex)
        {
            Error = $"Database error while looking up customer: {ex.Message}";
        }

        return Reload(branchId, associateId);
    }

    public IActionResult OnPostUseGuest()
    {
        if (!TryGetSessionContext(out int branchId, out int associateId))
            return RedirectToPage("/Index");

        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName))
        {
            Error = "First name and last name are required for a guest customer.";
        }
        else if (FirstName.Trim().Length > 30 || LastName.Trim().Length > 30)
        {
            Error = "First name and last name must be 30 characters or fewer.";
        }
        else if (!string.IsNullOrWhiteSpace(Phone) && Phone.Trim().Length > 30)
        {
            Error = "Phone number must be 30 characters or fewer.";
        }
        else if (!string.IsNullOrWhiteSpace(Email) && !IsValidDbEmail(Email.Trim()))
        {
            Error = "Enter a valid email address (or leave it blank for a guest customer).";
        }
        else
        {
            SelectedCustomerId = null;
            IsGuestCustomer = true;
            SelectedCustomer = $"Guest: {FirstName.Trim()} {LastName.Trim()}";
            Message = "Guest customer set. A customer record will be created when you submit the order.";
        }

        return Reload(branchId, associateId);
    }

    // ---------- Variants & draft lines ----------
    public IActionResult OnPostSearchVariants()
    {
        if (!TryGetSessionContext(out int branchId, out int associateId))
            return RedirectToPage("/Index");

        ModelState.Clear();
        Load(branchId, associateId);

        if (VariantOptions.Count == 0 && !string.IsNullOrWhiteSpace(VariantSearch))
            Error = $"No in-stock variants found matching '{VariantSearch.Trim()}' at this branch.";

        return Page();
    }

    public IActionResult OnPostAddLine()
    {
        if (!TryGetSessionContext(out int branchId, out int associateId))
            return RedirectToPage("/Index");

        if (string.IsNullOrWhiteSpace(SelectedSku))
        {
            Error = "Select a variant first.";
            return Reload(branchId, associateId);
        }

        if (Quantity is null or < 1)
        {
            Error = "Quantity must be at least 1.";
            return Reload(branchId, associateId);
        }

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            Error = "Database connection string 'DefaultConnection' is missing in appsettings.json.";
            return Reload(branchId, associateId);
        }

        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            const string sql = @"
                SELECT
                    PV.SKU,
                    CI.Item_Name,
                    PV.Color,
                    PV.Item_Size,
                    CI.Base_Price,
                    S.Quantity_In_Stock
                FROM Stocks S
                JOIN Product_Variant PV ON S.SKU = PV.SKU
                JOIN Clothing_Item CI ON PV.Item_ID = CI.Item_ID
                WHERE S.Branch_ID = @BranchID
                  AND S.SKU = @SKU;";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BranchID", branchId);
            cmd.Parameters.AddWithValue("@SKU", SelectedSku.Trim());

            using var r = cmd.ExecuteReader();
            if (!r.Read())
            {
                Error = $"Variant '{SelectedSku}' is not available at this branch.";
                return Reload(branchId, associateId);
            }

            string sku = r.GetString(0);
            string itemName = r.GetString(1);
            string color = r.GetString(2);
            string size = r.GetString(3);
            decimal unitPrice = r.GetDecimal(4);
            int availableQty = r.IsDBNull(5) ? 0 : r.GetInt32(5);

            var existing = ReadDraft();
            int alreadyInDraft = existing
                .Where(l => string.Equals(l.Sku, sku, StringComparison.OrdinalIgnoreCase))
                .Sum(l => l.Quantity);

            if (alreadyInDraft + Quantity.Value > availableQty)
            {
                Error = $"Only {availableQty} unit(s) of {sku} available at this branch.";
            }
            else
            {
                var line = existing.FirstOrDefault(l => string.Equals(l.Sku, sku, StringComparison.OrdinalIgnoreCase));
                if (line != null)
                {
                    line.Quantity += Quantity.Value;
                    line.UnitPrice = unitPrice;
                }
                else
                {
                    existing.Add(new OrderLineRow
                    {
                        Sku = sku,
                        ItemName = itemName,
                        Variant = $"{color} / {size}",
                        Quantity = Quantity.Value,
                        UnitPrice = unitPrice
                    });
                }

                DraftJson = JsonSerializer.Serialize(existing);
                SelectedSku = null;
                Quantity = null;
            }
        }
        catch (SqlException ex)
        {
            Error = $"Database error while checking variant stock: {ex.Message}";
        }

        return Reload(branchId, associateId);
    }

    public IActionResult OnPostRemoveLine(int index)
    {
        if (!TryGetSessionContext(out int branchId, out int associateId))
            return RedirectToPage("/Index");

        var existing = ReadDraft();
        if (index >= 0 && index < existing.Count)
            existing.RemoveAt(index);

        DraftJson = JsonSerializer.Serialize(existing);
        return Reload(branchId, associateId);
    }

    // ---------- Create In-Store order ----------
    public IActionResult OnPostCreateOrder()
    {
        if (!TryGetSessionContext(out int branchId, out int associateId))
            return RedirectToPage("/Index");

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            Error = "Database connection string 'DefaultConnection' is missing in appsettings.json.";
            return Reload(branchId, associateId);
        }

        var lines = ReadDraft()
            .GroupBy(l => l.Sku.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new OrderLineRow
            {
                Sku = g.Key,
                Quantity = g.Sum(x => x.Quantity)
            })
            .ToList();

        if (!SelectedCustomerId.HasValue && !IsGuestCustomer)
        {
            Error = "Select a registered customer or click 'Use guest customer' first.";
            return Reload(branchId, associateId);
        }

        if (IsGuestCustomer)
        {
            if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName))
            {
                Error = "First name and last name are required for a guest customer.";
                return Reload(branchId, associateId);
            }
            if (FirstName.Trim().Length > 30 || LastName.Trim().Length > 30)
            {
                Error = "First name and last name must be 30 characters or fewer.";
                return Reload(branchId, associateId);
            }
            if (!string.IsNullOrWhiteSpace(Phone) && Phone.Trim().Length > 30)
            {
                Error = "Phone number must be 30 characters or fewer.";
                return Reload(branchId, associateId);
            }
            if (!string.IsNullOrWhiteSpace(Email) && !IsValidDbEmail(Email.Trim()))
            {
                Error = "Enter a valid email address for the guest customer (or leave it blank).";
                return Reload(branchId, associateId);
            }
        }

        if (lines.Count == 0 || lines.Any(l => l.Quantity < 1))
        {
            Error = "Add at least one valid order line item.";
            return Reload(branchId, associateId);
        }

        if (!PaymentMethods.Contains(PaymentMethod))
        {
            Error = "Select a valid payment method.";
            return Reload(branchId, associateId);
        }

        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                int customerId;
                if (SelectedCustomerId.HasValue)
                {
                    using var cmdCheckCust = new SqlCommand(
                        "SELECT COUNT(1) FROM Customer WHERE Account_ID = @CustomerID;", conn, tx);
                    cmdCheckCust.Parameters.AddWithValue("@CustomerID", SelectedCustomerId.Value);

                    if (Convert.ToInt32(cmdCheckCust.ExecuteScalar()) == 0)
                    {
                        tx.Rollback();
                        Error = "Selected customer was not found in the database. Look up the customer again.";
                        return Reload(branchId, associateId);
                    }
                    customerId = SelectedCustomerId.Value;
                }
                else
                {
                    string guestEmail = string.IsNullOrWhiteSpace(Email)
                        ? $"guest_{Guid.NewGuid():N}"[..14] + "@walkin.voguegrid.local"
                        : Email.Trim().ToLower();

                    if (!string.IsNullOrWhiteSpace(Email))
                    {
                        using var cmdCheckEmail = new SqlCommand(
                            "SELECT COUNT(1) FROM Account WHERE Email = @Email;", conn, tx);
                        cmdCheckEmail.Parameters.AddWithValue("@Email", guestEmail);

                        if (Convert.ToInt32(cmdCheckEmail.ExecuteScalar()) > 0)
                        {
                            tx.Rollback();
                            Error = $"An account with email '{guestEmail}' already exists. Use 'Find customer' instead.";
                            return Reload(branchId, associateId);
                        }
                    }

                    using (var cmdNextAcc = new SqlCommand(
                        "SELECT ISNULL(MAX(Account_ID), 0) + 1 FROM Account WITH (UPDLOCK, HOLDLOCK);", conn, tx))
                    {
                        customerId = Convert.ToInt32(cmdNextAcc.ExecuteScalar());
                    }

                    string guestUsername = $"guest_{Guid.NewGuid():N}"[..18];
                    string guestPhone = string.IsNullOrWhiteSpace(Phone) ? "N/A" : Phone.Trim();
                    string lockedPasswordHash = "!GUEST_LOCKED!" + Guid.NewGuid().ToString("N");

                    const string insertAccSql = @"
                        INSERT INTO Account (Account_ID, Username, Email, Password_Hash, Phone_Number, First_Name, Last_Name)
                        VALUES (@AccountID, @Username, @Email, @PasswordHash, @PhoneNumber, @FirstName, @LastName);";

                    using (var cmdAcc = new SqlCommand(insertAccSql, conn, tx))
                    {
                        cmdAcc.Parameters.AddWithValue("@AccountID", customerId);
                        cmdAcc.Parameters.AddWithValue("@Username", guestUsername);
                        cmdAcc.Parameters.AddWithValue("@Email", guestEmail);
                        cmdAcc.Parameters.AddWithValue("@PasswordHash", lockedPasswordHash);
                        cmdAcc.Parameters.AddWithValue("@PhoneNumber", guestPhone);
                        cmdAcc.Parameters.AddWithValue("@FirstName", FirstName!.Trim());
                        cmdAcc.Parameters.AddWithValue("@LastName", LastName!.Trim());
                        cmdAcc.ExecuteNonQuery();
                    }

                    const string insertCustSql = @"
                        INSERT INTO Customer (Account_ID, Preferred_Size, Address_City, Address_Street, Building_No)
                        VALUES (@AccountID, NULL, NULL, NULL, NULL);";

                    using (var cmdCust = new SqlCommand(insertCustSql, conn, tx))
                    {
                        cmdCust.Parameters.AddWithValue("@AccountID", customerId);
                        cmdCust.ExecuteNonQuery();
                    }
                }

                // Re-read authoritative prices from DB and calculate total
                decimal totalAmount = 0m;
                foreach (var line in lines)
                {
                    const string priceSql = @"
                        SELECT CI.Base_Price
                        FROM Stocks S
                        JOIN Product_Variant PV ON S.SKU = PV.SKU
                        JOIN Clothing_Item CI ON PV.Item_ID = CI.Item_ID
                        WHERE S.Branch_ID = @BranchID AND S.SKU = @SKU;";

                    using var cmdPrice = new SqlCommand(priceSql, conn, tx);
                    cmdPrice.Parameters.AddWithValue("@BranchID", branchId);
                    cmdPrice.Parameters.AddWithValue("@SKU", line.Sku);

                    var scalarPrice = cmdPrice.ExecuteScalar();
                    if (scalarPrice == null || scalarPrice == DBNull.Value)
                    {
                        tx.Rollback();
                        Error = $"SKU '{line.Sku}' is not stocked at this branch.";
                        return Reload(branchId, associateId);
                    }

                    line.UnitPrice = Convert.ToDecimal(scalarPrice);
                    totalAmount += line.UnitPrice * line.Quantity;
                }

                if (totalAmount > 99999.99m)
                {
                    tx.Rollback();
                    Error = "Order total exceeds the maximum allowed amount (99,999.99) for DECIMAL(7,2).";
                    return Reload(branchId, associateId);
                }

                int paymentId;
                using (var cmdNextPay = new SqlCommand(
                    "SELECT ISNULL(MAX(Payment_ID), 0) + 1 FROM Payment WITH (UPDLOCK, HOLDLOCK);", conn, tx))
                {
                    paymentId = Convert.ToInt32(cmdNextPay.ExecuteScalar());
                }

                const string insertPaySql = @"
                    INSERT INTO Payment (Payment_ID, Amount_Paid, Payment_Method)
                    VALUES (@PaymentID, @AmountPaid, @PaymentMethod);";

                using (var cmdPay = new SqlCommand(insertPaySql, conn, tx))
                {
                    cmdPay.Parameters.AddWithValue("@PaymentID", paymentId);
                    cmdPay.Parameters.AddWithValue("@AmountPaid", totalAmount);
                    cmdPay.Parameters.AddWithValue("@PaymentMethod", PaymentMethod);
                    cmdPay.ExecuteNonQuery();
                }

                int orderId;
                using (var cmdNextOrd = new SqlCommand(
                    "SELECT ISNULL(MAX(Order_ID), 0) + 1 FROM Customer_Order WITH (UPDLOCK, HOLDLOCK);", conn, tx))
                {
                    orderId = Convert.ToInt32(cmdNextOrd.ExecuteScalar());
                }

                const string insertOrderSql = @"
                    INSERT INTO Customer_Order (Order_ID, Total_Amount, Order_Type, Order_Status, Customer_ID, Branch_ID, Sales_Associate_ID, Payment_ID)
                    VALUES (@OrderID, @TotalAmount, 'In-Store', 'Delivered', @CustomerID, @BranchID, @AssociateID, @PaymentID);";

                using (var cmdOrder = new SqlCommand(insertOrderSql, conn, tx))
                {
                    cmdOrder.Parameters.AddWithValue("@OrderID", orderId);
                    cmdOrder.Parameters.AddWithValue("@TotalAmount", totalAmount);
                    cmdOrder.Parameters.AddWithValue("@CustomerID", customerId);
                    cmdOrder.Parameters.AddWithValue("@BranchID", branchId);
                    cmdOrder.Parameters.AddWithValue("@AssociateID", associateId);
                    cmdOrder.Parameters.AddWithValue("@PaymentID", paymentId);
                    cmdOrder.ExecuteNonQuery();
                }

                const string deductStockSql = @"
                    UPDATE Stocks
                    SET Quantity_In_Stock = Quantity_In_Stock - @Quantity
                    WHERE Branch_ID = @BranchID
                      AND SKU = @SKU
                      AND Quantity_In_Stock >= @Quantity;";

                const string insertLineSql = @"
                    INSERT INTO Order_Item (Order_ID, SKU, Quantity, Unit_Price)
                    VALUES (@OrderID, @SKU, @Quantity, @UnitPrice);";

                foreach (var line in lines)
                {
                    using (var cmdDeduct = new SqlCommand(deductStockSql, conn, tx))
                    {
                        cmdDeduct.Parameters.AddWithValue("@Quantity", line.Quantity);
                        cmdDeduct.Parameters.AddWithValue("@BranchID", branchId);
                        cmdDeduct.Parameters.AddWithValue("@SKU", line.Sku);

                        if (cmdDeduct.ExecuteNonQuery() == 0)
                        {
                            tx.Rollback();
                            Error = $"Insufficient stock for SKU '{line.Sku}' at this branch.";
                            return Reload(branchId, associateId);
                        }
                    }

                    using (var cmdLine = new SqlCommand(insertLineSql, conn, tx))
                    {
                        cmdLine.Parameters.AddWithValue("@OrderID", orderId);
                        cmdLine.Parameters.AddWithValue("@SKU", line.Sku);
                        cmdLine.Parameters.AddWithValue("@Quantity", line.Quantity);
                        cmdLine.Parameters.AddWithValue("@UnitPrice", line.UnitPrice);
                        cmdLine.ExecuteNonQuery();
                    }
                }

                tx.Commit();
                FlashMessage = $"Order #{orderId} created, payment #{paymentId} recorded, and branch stock updated.";
                return RedirectToPage(new { SelectedOrderId = orderId });
            }
            catch (SqlException ex)
            {
                tx.Rollback();
                Error = $"Could not create order: {ex.Message}";
                return Reload(branchId, associateId);
            }
        }
        catch (SqlException ex)
        {
            Error = $"Database connection error: {ex.Message}";
            return Reload(branchId, associateId);
        }
    }

    public IActionResult OnPostCancelOrder()
    {
        if (!TryGetSessionContext(out _, out _))
            return RedirectToPage("/Index");

        FlashMessage = "In-store order cancelled.";
        return RedirectToPage();
    }

    // ---------- Helpers ----------
    private IActionResult RedirectToCurrentFilters() =>
        RedirectToPage(new
        {
            SelectedOrderId,
            Search,
            StatusFilter,
            TypeFilter,
            DateFilter = DateFilter?.ToString("yyyy-MM-dd")
        });

    private IActionResult Reload(int branchId, int associateId)
    {
        ModelState.Clear();
        Load(branchId, associateId);
        return Page();
    }

    private static bool IsValidDbEmail(string email)
    {
        if (email.Length > 100 || email.Contains(' ')) return false;
        int at = email.IndexOf('@');
        if (at <= 0) return false;
        int dot = email.IndexOf('.', at + 1);
        return dot > at + 1 && dot < email.Length - 1;
    }

    private List<OrderLineRow> ReadDraft()
    {
        if (string.IsNullOrWhiteSpace(DraftJson)) return new();
        try { return JsonSerializer.Deserialize<List<OrderLineRow>>(DraftJson) ?? new(); }
        catch (JsonException) { return new(); }
    }

    private void Load(int branchId, int associateId)
    {
        Draft = ReadDraft();

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            Error ??= "Database connection string 'DefaultConnection' is missing in appsettings.json.";
            return;
        }

        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            LoadBranchAndAssociate(conn, branchId, associateId);
            LoadSummaryCards(conn, branchId);
            LoadOrders(conn, branchId);

            if (SelectedOrderId == null && Orders.Count > 0)
                SelectedOrderId = Orders[0].OrderId;

            if (SelectedOrderId.HasValue)
                LoadSelectedOrder(conn, branchId, SelectedOrderId.Value);

            LoadVariantOptions(conn, branchId);
        }
        catch (SqlException ex)
        {
            Error ??= $"Database error while loading orders dashboard: {ex.Message}";
        }
    }

    private void LoadBranchAndAssociate(SqlConnection conn, int branchId, int associateId)
    {
        const string branchSql = @"
            SELECT Branch_Name, City, Street, Building_No
            FROM Store_Branch
            WHERE Branch_ID = @BranchID;";

        using (var cmd = new SqlCommand(branchSql, conn))
        {
            cmd.Parameters.AddWithValue("@BranchID", branchId);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                Branch = new BranchInfo
                {
                    Name = r.GetString(0),
                    Address = $"{r.GetString(3)} {r.GetString(2)}, {r.GetString(1)}"
                };
            }
            else
            {
                Branch = new BranchInfo { Name = $"Branch #{branchId}", Address = "-" };
            }
        }

        const string assocSql = @"
            SELECT First_Name, Last_Name
            FROM Account
            WHERE Account_ID = @AccountID;";

        using (var cmd = new SqlCommand(assocSql, conn))
        {
            cmd.Parameters.AddWithValue("@AccountID", associateId);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                string first = r.GetString(0);
                string last = r.IsDBNull(1) ? "" : r.GetString(1);
                AssociateName = $"{first} {last}".Trim();
            }
            else
            {
                AssociateName = $"Associate #{associateId}";
            }
        }
    }

    private void LoadSummaryCards(SqlConnection conn, int branchId)
    {
        using (var cmd = new SqlCommand(
            "SELECT COUNT(*) FROM Customer_Order WHERE Branch_ID = @BranchID;", conn))
        {
            cmd.Parameters.AddWithValue("@BranchID", branchId);
            BranchOrderCount = Convert.ToInt32(cmd.ExecuteScalar());
        }

        using (var cmd = new SqlCommand(
            "SELECT COUNT(*) FROM Customer_Order WHERE Branch_ID = @BranchID AND Order_Status = 'Processing';", conn))
        {
            cmd.Parameters.AddWithValue("@BranchID", branchId);
            ProcessingCount = Convert.ToInt32(cmd.ExecuteScalar());
        }

        using (var cmd = new SqlCommand(@"
            SELECT COUNT(*)
            FROM Return_Exchange RE
            JOIN Customer_Order CO ON RE.Order_ID = CO.Order_ID
            WHERE CO.Branch_ID = @BranchID AND RE.Request_Status = 'Pending';", conn))
        {
            cmd.Parameters.AddWithValue("@BranchID", branchId);
            OpenReturnCount = Convert.ToInt32(cmd.ExecuteScalar());
        }

        using (var cmd = new SqlCommand(
            "SELECT COUNT(*) FROM Stocks WHERE Branch_ID = @BranchID AND Quantity_In_Stock <= Reorder_Threshold;", conn))
        {
            cmd.Parameters.AddWithValue("@BranchID", branchId);
            LowStockCount = Convert.ToInt32(cmd.ExecuteScalar());
        }
    }

    private void LoadOrders(SqlConnection conn, int branchId)
    {
        const string sql = @"
            SELECT
                CO.Order_ID,
                CO.Order_Date,
                A.First_Name,
                A.Last_Name,
                A.Phone_Number,
                CO.Order_Type,
                CO.Order_Status,
                CO.Total_Amount,
                P.Payment_Method
            FROM Customer_Order CO
            JOIN Account A ON CO.Customer_ID = A.Account_ID
            JOIN Payment P ON CO.Payment_ID = P.Payment_ID
            WHERE CO.Branch_ID = @BranchID
              AND (@OrderStatus IS NULL OR CO.Order_Status = @OrderStatus)
              AND (@OrderType IS NULL OR CO.Order_Type = @OrderType)
              AND (@StartDate IS NULL OR CO.Order_Date >= @StartDate)
              AND (@EndDate IS NULL OR CO.Order_Date < @EndDate)
              AND (@Search IS NULL
                   OR CAST(CO.Order_ID AS VARCHAR(20)) LIKE '%' + @Search + '%'
                   OR (A.First_Name + ' ' + ISNULL(A.Last_Name, '')) LIKE '%' + @Search + '%'
                   OR A.Phone_Number LIKE '%' + @Search + '%')
            ORDER BY CO.Order_Date DESC;";

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@BranchID", branchId);
        cmd.Parameters.AddWithValue("@OrderStatus", string.IsNullOrWhiteSpace(StatusFilter) ? DBNull.Value : StatusFilter.Trim());
        cmd.Parameters.AddWithValue("@OrderType", string.IsNullOrWhiteSpace(TypeFilter) ? DBNull.Value : TypeFilter.Trim());
        cmd.Parameters.AddWithValue("@StartDate", DateFilter.HasValue ? DateFilter.Value.Date : DBNull.Value);
        cmd.Parameters.AddWithValue("@EndDate", DateFilter.HasValue ? DateFilter.Value.Date.AddDays(1) : DBNull.Value);
        cmd.Parameters.AddWithValue("@Search", string.IsNullOrWhiteSpace(Search) ? DBNull.Value : Search.Trim());

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            string first = r.GetString(2);
            string last = r.IsDBNull(3) ? "" : r.GetString(3);

            Orders.Add(new OrderSummaryRow
            {
                OrderId = r.GetInt32(0),
                Date = r.GetDateTime(1),
                Customer = $"{first} {last}".Trim(),
                Phone = r.GetString(4),
                Type = r.GetString(5),
                Status = r.GetString(6),
                Total = r.GetDecimal(7),
                PaymentMethod = r.GetString(8)
            });
        }
    }

    private void LoadSelectedOrder(SqlConnection conn, int branchId, int orderId)
    {
        const string headerSql = @"
            SELECT
                CO.Order_ID,
                CO.Order_Type,
                CO.Order_Status,
                CO.Total_Amount,
                A.First_Name,
                A.Last_Name,
                A.Phone_Number,
                C.Address_City,
                C.Address_Street,
                C.Building_No,
                P.Payment_ID,
                P.Payment_Method,
                P.Payment_Date
            FROM Customer_Order CO
            JOIN Account A ON CO.Customer_ID = A.Account_ID
            JOIN Customer C ON CO.Customer_ID = C.Account_ID
            JOIN Payment P ON CO.Payment_ID = P.Payment_ID
            WHERE CO.Order_ID = @OrderID
              AND CO.Branch_ID = @BranchID;";

        using (var cmd = new SqlCommand(headerSql, conn))
        {
            cmd.Parameters.AddWithValue("@OrderID", orderId);
            cmd.Parameters.AddWithValue("@BranchID", branchId);

            using var r = cmd.ExecuteReader();
            if (!r.Read())
            {
                SelectedOrder = null;
                return;
            }

            string orderType = r.GetString(1);
            string first = r.GetString(4);
            string last = r.IsDBNull(5) ? "" : r.GetString(5);
            string phone = r.GetString(6);
            string city = r.IsDBNull(7) ? "" : r.GetString(7);
            string street = r.IsDBNull(8) ? "" : r.GetString(8);
            string bldg = r.IsDBNull(9) ? "" : r.GetString(9);
            int payId = r.GetInt32(10);
            string payMethod = r.GetString(11);
            DateTime payDate = r.GetDateTime(12);

            string customerName = $"{first} {last}".Trim();
            string address = string.Join(" ", new[] { bldg, street }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (!string.IsNullOrWhiteSpace(city))
                address = string.IsNullOrWhiteSpace(address) ? city : $"{address}, {city}";

            string fulfillment = orderType == "Online" && !string.IsNullOrWhiteSpace(address)
                ? $"{customerName} ({phone}) · Online delivery: {address}"
                : $"{customerName} ({phone}) · {orderType} / {Branch.Name}";

            SelectedOrder = new OrderDetailRow
            {
                OrderId = r.GetInt32(0),
                Status = r.GetString(2),
                Total = r.GetDecimal(3),
                Fulfillment = fulfillment,
                PaymentSummary = $"{payMethod} · Payment #{payId} · {payDate:yyyy-MM-dd HH:mm}"
            };
        }

        const string linesSql = @"
            SELECT
                OI.SKU,
                CI.Item_Name,
                PV.Color,
                PV.Item_Size,
                OI.Quantity,
                OI.Unit_Price
            FROM Order_Item OI
            JOIN Product_Variant PV ON OI.SKU = PV.SKU
            JOIN Clothing_Item CI ON PV.Item_ID = CI.Item_ID
            WHERE OI.Order_ID = @OrderID
            ORDER BY OI.SKU;";

        using (var cmd = new SqlCommand(linesSql, conn))
        {
            cmd.Parameters.AddWithValue("@OrderID", orderId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                SelectedOrder.Lines.Add(new OrderLineRow
                {
                    Sku = r.GetString(0),
                    ItemName = r.GetString(1),
                    Variant = $"{r.GetString(2)} / {r.GetString(3)}",
                    Quantity = r.GetInt32(4),
                    UnitPrice = r.IsDBNull(5) ? 0m : r.GetDecimal(5)
                });
            }
        }
    }

    private void LoadVariantOptions(SqlConnection conn, int branchId)
    {
        const string sql = @"
            SELECT
                PV.SKU,
                CI.Item_Name,
                PV.Color,
                PV.Item_Size,
                CI.Base_Price,
                S.Quantity_In_Stock
            FROM Stocks S
            JOIN Product_Variant PV ON S.SKU = PV.SKU
            JOIN Clothing_Item CI ON PV.Item_ID = CI.Item_ID
            WHERE S.Branch_ID = @BranchID
              AND S.Quantity_In_Stock > 0
              AND (@SearchText IS NULL
                   OR PV.SKU LIKE '%' + @SearchText + '%'
                   OR CI.Item_Name LIKE '%' + @SearchText + '%'
                   OR CI.Category LIKE '%' + @SearchText + '%')
            ORDER BY CI.Item_Name, PV.SKU;";

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@BranchID", branchId);
        cmd.Parameters.AddWithValue("@SearchText", string.IsNullOrWhiteSpace(VariantSearch) ? DBNull.Value : VariantSearch.Trim());

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            VariantOptions.Add(new VariantOptionRow
            {
                Sku = r.GetString(0),
                ItemName = r.GetString(1),
                Color = r.GetString(2),
                Size = r.GetString(3),
                UnitPrice = r.GetDecimal(4),
                AvailableQty = r.GetInt32(5)
            });
        }
    }
}