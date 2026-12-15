using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace VogueGrid.Pages.Associate
{
    public class ReturnsQueueModel : PageModel
    {
        private readonly IConfiguration _config;

        public ReturnsQueueModel(IConfiguration config)
        {
            _config = config;
        }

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

        public string AssignedBranch { get; set; } = string.Empty;

        [TempData]
        public string? ActionMessage { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? StatusFilter { get; set; }

        public List<ReturnRequestRow> Requests { get; set; } = new();

        private int GetBranchId() => HttpContext.Session.GetInt32("BranchID") ?? 1;
        private int GetAssociateId() => HttpContext.Session.GetInt32("AccountID") ?? 1;

        public void OnGet()
        {
            LoadQueueFromDatabase();
        }

        public IActionResult OnPostApprove(int returnId, string sku, int qty, string requestType, string? replacementSku)
        {
            int branchId = GetBranchId();
            int associateId = GetAssociateId();
            string connStr = _config.GetConnectionString("DefaultConnection")!;

            using SqlConnection conn = new(connStr);
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction();

            try
            {
                // exact s03-2
                string updateStatusSql = @"
                    UPDATE Return_Exchange
                    SET Request_Status = @NewStatus,
                        Handled_By = @AssociateID
                    WHERE Return_ID = @ReturnID;";

                using (SqlCommand cmdStatus = new(updateStatusSql, conn, tx))
                {
                    cmdStatus.Parameters.AddWithValue("@NewStatus", "Approved");
                    cmdStatus.Parameters.AddWithValue("@AssociateID", associateId);
                    cmdStatus.Parameters.AddWithValue("@ReturnID", returnId);
                    cmdStatus.ExecuteNonQuery();
                }

                // exact s03-3
                string restockSql = @"
                    UPDATE Stocks
                    SET Quantity_In_Stock = Quantity_In_Stock + @ReturnedQuantity
                    WHERE Branch_ID = @BranchID AND SKU = @ReturnedSKU;";

                using (SqlCommand cmdRestock = new(restockSql, conn, tx))
                {
                    cmdRestock.Parameters.AddWithValue("@ReturnedQuantity", qty);
                    cmdRestock.Parameters.AddWithValue("@BranchID", branchId);
                    cmdRestock.Parameters.AddWithValue("@ReturnedSKU", sku);
                    cmdRestock.ExecuteNonQuery();
                }

                // exact s03-4
                if (requestType == "Exchange" && !string.IsNullOrWhiteSpace(replacementSku))
                {
                    string deductSql = @"
                        UPDATE Stocks
                        SET Quantity_In_Stock = Quantity_In_Stock - @ExchangeQuantity
                        WHERE Branch_ID = @BranchID AND SKU = @ReplacementSKU;";

                    using SqlCommand cmdDeduct = new(deductSql, conn, tx);
                    {
                        cmdDeduct.Parameters.AddWithValue("@ExchangeQuantity", qty);
                        cmdDeduct.Parameters.AddWithValue("@BranchID", branchId);
                        cmdDeduct.Parameters.AddWithValue("@ReplacementSKU", replacementSku.Trim());

                        int rows = cmdDeduct.ExecuteNonQuery();
                        if (rows == 0)
                        {
                            tx.Rollback();
                            ActionMessage = $"Replacement SKU '{replacementSku}' does not exist in this branch's stock.";
                            return RedirectToPage(new { StatusFilter });
                        }
                    }
                }

                tx.Commit();
                ActionMessage = requestType == "Exchange"
                    ? $"Request #{returnId} Approved: Restocked +{qty} of {sku} and deducted -{qty} of {replacementSku}."
                    : $"Request #{returnId} Approved: Restocked +{qty} of {sku}.";
            }
            catch (SqlException ex)
            {
                // Catches CHECK (Quantity_In_Stock >= 0) if replacement stock is insufficient
                tx.Rollback();
                ActionMessage = $"Cannot approve request #{returnId}: {ex.Message}";
            }

            return RedirectToPage(new { StatusFilter });
        }

        public IActionResult OnPostReject(int returnId)
        {
            int associateId = GetAssociateId();
            string connStr = _config.GetConnectionString("DefaultConnection")!;

            using SqlConnection conn = new(connStr);
            conn.Open();

            // exact ws03-2
            string sql = @"
                UPDATE Return_Exchange
                SET Request_Status = @NewStatus,
                    Handled_By = @AssociateID
                WHERE Return_ID = @ReturnID;";

            using SqlCommand cmd = new(sql, conn);
            cmd.Parameters.AddWithValue("@NewStatus", "Rejected");
            cmd.Parameters.AddWithValue("@AssociateID", associateId);
            cmd.Parameters.AddWithValue("@ReturnID", returnId);
            cmd.ExecuteNonQuery();

            ActionMessage = $"Request #{returnId} marked as Rejected.";
            return RedirectToPage(new { StatusFilter });
        }

        public IActionResult OnPostDelete(int returnId)
        {
            string connStr = _config.GetConnectionString("DefaultConnection")!;

            using SqlConnection conn = new(connStr);
            conn.Open();

            // exact s03-5
            string sql = @"
                DELETE FROM Return_Exchange
                WHERE Return_ID = @ReturnID AND Request_Status = 'Pending';";

            using SqlCommand cmd = new(sql, conn);
            cmd.Parameters.AddWithValue("@ReturnID", returnId);
            cmd.ExecuteNonQuery();

            ActionMessage = $"Pending request #{returnId} deleted from queue.";
            return RedirectToPage(new { StatusFilter });
        }

        private void LoadQueueFromDatabase()
        {
            int branchId = GetBranchId();
            string connStr = _config.GetConnectionString("DefaultConnection")!;

            using SqlConnection conn = new(connStr);
            conn.Open();

            using (SqlCommand cmdBranch = new("SELECT Branch_Name FROM Store_Branch WHERE Branch_ID = @BranchID;", conn))
            {
                cmdBranch.Parameters.AddWithValue("@BranchID", branchId);
                AssignedBranch = cmdBranch.ExecuteScalar()?.ToString() ?? $"Branch #{branchId}";
            }

            // exact s03-1
            string sql = @"
                SELECT 
                    RE.Return_ID,
                    RE.Order_ID,
                    A.First_Name,
                    A.Last_Name,
                    RE.SKU,
                    RE.Request_Type,
                    RE.Quantity,
                    RE.Reason,
                    RE.Request_Date,
                    RE.Request_Status
                FROM Return_Exchange RE
                JOIN Customer_Order CO ON RE.Order_ID = CO.Order_ID
                JOIN Account A ON CO.Customer_ID = A.Account_ID
                WHERE CO.Branch_ID = @BranchID
                  AND (@StatusFilter IS NULL OR RE.Request_Status = @StatusFilter)
                ORDER BY RE.Request_Date DESC;";

            using SqlCommand cmd = new(sql, conn);
            cmd.Parameters.AddWithValue("@BranchID", branchId);
            cmd.Parameters.AddWithValue("@StatusFilter", string.IsNullOrEmpty(StatusFilter) ? DBNull.Value : StatusFilter);

            using SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string firstName = reader.GetString(2);
                string lastName = reader.IsDBNull(3) ? "" : reader.GetString(3);

                Requests.Add(new ReturnRequestRow
                {
                    Return_ID = reader.GetInt32(0),
                    Order_ID = reader.GetInt32(1),
                    CustomerName = $"{firstName} {lastName}".Trim(),
                    SKU = reader.GetString(4),
                    Request_Type = reader.GetString(5),
                    Quantity = reader.GetInt32(6),
                    Reason = reader.GetString(7),
                    Request_Date = reader.GetDateTime(8),
                    Request_Status = reader.GetString(9)
                });
            }
        }
    }
}