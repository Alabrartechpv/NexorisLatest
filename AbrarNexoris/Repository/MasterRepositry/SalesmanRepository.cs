using ModelClass;
using ModelClass.Master;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml.Linq;

namespace Repository.MasterRepositry
{
    public sealed class SalesmanRepository : BaseRepostitory
    {
        private SqlConnection Connection => (SqlConnection)DataConnection;

        public bool IsInstalled()
        {
            if (Connection.State != ConnectionState.Open) Connection.Open();
            return Exists(Connection, null);
        }

        private static bool Exists(SqlConnection connection, SqlTransaction transaction)
        {
            using (var command = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.POS_SalesmanPostDocument',N'P') IS NULL THEN 0 ELSE 1 END", connection, transaction))
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
        }

        public void EnsureInstalled()
        {
            if (IsInstalled())
            {
                using (var command = new SqlCommand("SELECT CASE WHEN COL_LENGTH(N'dbo.SalesmanMaster',N'CancelFlag') IS NOT NULL AND EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=1 AND major_id=OBJECT_ID(N'dbo.SalesmanStockMovement') AND minor_id=0 AND name=N'IncentiveSalesValueBasis') AND OBJECT_ID(N'dbo.POS_SalesmanAssignmentItems',N'P') IS NOT NULL AND OBJECT_ID(N'dbo.POS_SalesmanSetAssignedQty',N'P') IS NOT NULL AND OBJECT_ID(N'dbo.POS_SalesmanGroupItemReport',N'P') IS NOT NULL AND EXISTS(SELECT 1 FROM sys.parameters WHERE object_id=OBJECT_ID(N'dbo.POS_SalesmanStockReport') AND name=N'@IncludeHeldDetails') AND EXISTS(SELECT 1 FROM sys.parameters WHERE object_id=OBJECT_ID(N'dbo.POS_SalesmanStockReport') AND name=N'@IncludeAdjustmentDetails') AND EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=1 AND major_id=OBJECT_ID(N'dbo.POS_SalesmanStockReport') AND minor_id=0 AND name=N'SettlementDisplayNames') AND COL_LENGTH(N'dbo.SalesmanStockMovement',N'TaxAmt') IS NOT NULL AND COL_LENGTH(N'dbo.SalesmanStockMovement',N'CounterId') IS NOT NULL AND EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=1 AND major_id=OBJECT_ID(N'dbo.POS_SalesmanGroupItemReport') AND minor_id=0 AND name=N'PeriodActivityOnly') THEN 1 ELSE 0 END", Connection))
                    if (Convert.ToInt32(command.ExecuteScalar()) == 1) return;
            }
            if (!SessionContext.IsAdmin)
                throw new UnauthorizedAccessException("An administrator must install Salesman Master first.");

            using (var stream = typeof(SalesmanRepository).Assembly.GetManifestResourceStream("Repository.Scripts.POS_SalesmanStock.sql"))
            using (var reader = new StreamReader(stream ?? throw new InvalidOperationException("Salesman SQL script is missing.")))
            using (var transaction = Connection.BeginTransaction())
            {
                try
                {
                    foreach (string batch in Regex.Split(reader.ReadToEnd(), @"(?im)^\s*GO\s*$").Where(s => !string.IsNullOrWhiteSpace(s)))
                    {
                        using (var command = new SqlCommand(batch, Connection, transaction))
                        {
                            command.CommandTimeout = 120;
                            command.ExecuteNonQuery();
                        }
                    }
                    transaction.Commit();
                }
                catch
                {
                    if (transaction.Connection != null) transaction.Rollback();
                    throw;
                }
            }
        }

        private SqlCommand Command(string procedure)
        {
            if (Connection.State != ConnectionState.Open) Connection.Open();
            var command = new SqlCommand(procedure, Connection) { CommandType = CommandType.StoredProcedure };
            command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
            command.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
            return command;
        }

        public DataTable GetSalesmen(bool includeCancelled = false)
        {
            var table = new DataTable();
            if (!IsInstalled()) return table;
            using (var command = Command("dbo.POS_SalesmanMaster"))
            using (var adapter = new SqlDataAdapter(command))
            {
                if (includeCancelled) command.Parameters.AddWithValue("@IncludeCancelled", true);
                adapter.Fill(table);
            }
            return table;
        }

        public void Delete(int salesmanId)
        {
            using (var command = Command("dbo.POS_SalesmanMaster"))
            {
                command.Parameters.AddWithValue("@Operation", "DELETE");
                command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                command.ExecuteNonQuery();
            }
        }

        public DataTable GetLinkableUsers()
        {
            if (Connection.State != ConnectionState.Open) Connection.Open();
            using (var command = new SqlCommand(@"SELECT UserId, UserName FROM dbo.Users
WHERE CompanyId=@CompanyId AND ISNULL(IsDelete,0)=0 ORDER BY UserName;", Connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public int Save(SalesmanMasterModel model)
        {
            using (var command = Command("dbo.POS_SalesmanMaster"))
            {
                command.Parameters.AddWithValue("@Operation", "SAVE");
                command.Parameters.AddWithValue("@SalesmanId", model.SalesmanId);
                command.Parameters.AddWithValue("@Name", model.SalesmanName);
                command.Parameters.AddWithValue("@UserId", (object)model.UserId ?? DBNull.Value);
                command.Parameters.AddWithValue("@Phone", model.Phone ?? "");
                command.Parameters.AddWithValue("@JoiningDate", model.JoiningDate.Date);
                command.Parameters.AddWithValue("@Commission", model.CommissionPercent);
                command.Parameters.AddWithValue("@Incentive", model.IncentivePercent);
                command.Parameters.AddWithValue("@Target", model.SalesTarget);
                command.Parameters.AddWithValue("@Active", model.IsActive);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public DataSet Report(int salesmanId, DateTime from, DateTime to, long? itemId = null, bool includeHeldDetails = false, bool includeAdjustmentDetails = false)
        {
            using (var command = Command("dbo.POS_SalesmanStockReport"))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                command.Parameters.AddWithValue("@FromDate", from.Date);
                command.Parameters.AddWithValue("@ToDate", to.Date);
                command.Parameters.AddWithValue("@ItemId", (object)itemId ?? DBNull.Value);
                if (includeHeldDetails) command.Parameters.AddWithValue("@IncludeHeldDetails", true);
                if (includeAdjustmentDetails) command.Parameters.AddWithValue("@IncludeAdjustmentDetails", true);
                var result = new DataSet();
                adapter.Fill(result);
                return result;
            }
        }

        public DataSet GroupItemReport(int salesmanId, DateTime from, DateTime to)
        {
            using (var command = Command("dbo.POS_SalesmanGroupItemReport"))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                command.Parameters.AddWithValue("@FromDate", from.Date);
                command.Parameters.AddWithValue("@ToDate", to.Date);
                var result = new DataSet();
                adapter.Fill(result);
                result.Tables[0].TableName = "Salesmen";
                result.Tables[1].TableName = "Groups";
                result.Tables[2].TableName = "Items";
                result.Relations.Add("Group details", result.Tables[0].Columns["SalesmanId"], result.Tables[1].Columns["SalesmanId"], false);
                result.Relations.Add("Item details",
                    new[] { result.Tables[1].Columns["SalesmanId"], result.Tables[1].Columns["GroupId"] },
                    new[] { result.Tables[2].Columns["SalesmanId"], result.Tables[2].Columns["GroupId"] }, false);
                return result;
            }
        }

        public DataTable AssignmentItems()
        {
            using (var command = Command("dbo.POS_SalesmanAssignmentItems"))
            using (var adapter = new SqlDataAdapter(command))
            {
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public void AssignBatch(int salesmanId, IEnumerable<KeyValuePair<long, decimal>> quantities, string remarks)
        {
            if (Connection.State != ConnectionState.Open) Connection.Open();
            using (var transaction = Connection.BeginTransaction())
            {
                try
                {
                    foreach (var item in quantities)
                        Transfer(0, salesmanId, item.Key, item.Value, remarks, Guid.NewGuid(), false, transaction);
                    transaction.Commit();
                }
                catch
                {
                    if (transaction.Connection != null) transaction.Rollback();
                    throw;
                }
            }
        }

        public void ChangeAssignedQuantities(int salesmanId, IEnumerable<long> itemIds, decimal quantity, bool add, string remarks)
        {
            if (Connection.State != ConnectionState.Open) Connection.Open();
            using (var transaction = Connection.BeginTransaction())
            {
                try
                {
                    foreach (long itemId in itemIds.Distinct())
                    {
                        using (var command = Command("dbo.POS_SalesmanSetAssignedQty"))
                        {
                            command.Transaction = transaction;
                            command.Parameters.AddWithValue("@FinYearId", SessionContext.FinYearId);
                            command.Parameters.AddWithValue("@UserId", SessionContext.UserId);
                            command.Parameters.AddWithValue("@CounterId", SessionContext.CounterId);
                            command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                            command.Parameters.AddWithValue("@ItemId", itemId);
                            command.Parameters.AddWithValue("@Quantity", quantity);
                            command.Parameters.AddWithValue("@Add", add);
                            command.Parameters.AddWithValue("@Remarks", remarks ?? "");
                            command.Parameters.AddWithValue("@RequestId", Guid.NewGuid());
                            command.ExecuteNonQuery();
                        }
                    }
                    transaction.Commit();
                }
                catch
                {
                    if (transaction.Connection != null) transaction.Rollback();
                    throw;
                }
            }
        }

        
public void Transfer(int from, int to, long itemId, decimal qty, string remarks, Guid requestId, bool removeAll = false)
        {
            Transfer(from, to, itemId, qty, remarks, requestId, removeAll, null);
        }

        private void Transfer(int from, int to, long itemId, decimal qty, string remarks, Guid requestId, bool removeAll, SqlTransaction transaction)
        {
            using (var command = Command("dbo.POS_SalesmanStockAssignment"))
            {
                command.Parameters.AddWithValue("@FinYearId", SessionContext.FinYearId);
                command.Parameters.AddWithValue("@UserId", SessionContext.UserId);
                command.Parameters.AddWithValue("@CounterId", SessionContext.CounterId);
                command.Transaction = transaction;
                command.Parameters.AddWithValue("@FromSalesmanId", from);
                command.Parameters.AddWithValue("@ToSalesmanId", to);
                command.Parameters.AddWithValue("@ItemId", itemId);
                command.Parameters.AddWithValue("@Qty", qty);
                command.Parameters.AddWithValue("@Remarks", remarks ?? "");
                command.Parameters.AddWithValue("@RequestId", requestId);
                if (removeAll) command.Parameters.AddWithValue("@RemoveAll", true);
                command.ExecuteNonQuery();
            }
        }

        
public void Settle(int salesmanId, long itemId, decimal physicalQty, string remarks)
        {
            using (var command = Command("dbo.POS_SalesmanSettlement"))
            {
                command.Parameters.AddWithValue("@FinYearId", SessionContext.FinYearId);
                command.Parameters.AddWithValue("@UserId", SessionContext.UserId);
                command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                command.Parameters.AddWithValue("@ItemId", itemId);
                command.Parameters.AddWithValue("@PhysicalQty", physicalQty);
                command.Parameters.AddWithValue("@Remarks", remarks ?? "");
                command.ExecuteNonQuery();
            }
        }

        public Dictionary<long, decimal> FirstAssignedQuantities(int salesmanId)
        {
            if (Connection.State != ConnectionState.Open) Connection.Open();
            using (var command = new SqlCommand(@"
WITH Assignments AS
(
    SELECT d.ItemId, d.Qty, ROW_NUMBER() OVER (PARTITION BY d.ItemId ORDER BY h.AssignmentId) AS AssignmentRank
    FROM dbo.SalesmanStockAssignmentMaster h
    JOIN dbo.SalesmanStockAssignmentDetails d ON d.AssignmentId=h.AssignmentId
    WHERE h.CompanyId=@CompanyId AND h.BranchId=@BranchId AND h.ToSalesmanId=@SalesmanId
)
SELECT ItemId, Qty FROM Assignments WHERE AssignmentRank=1;", Connection))
            {
                command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                command.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                var quantities = new Dictionary<long, decimal>();
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) quantities.Add(reader.GetInt64(0), reader.GetDecimal(1));
                return quantities;
            }
        }

        public Dictionary<long, int> AssignedOwners()
        {
            var owners = new Dictionary<long, int>();
            if (!IsInstalled()) return owners;
            using (var command = new SqlCommand(@"SELECT ItemId, MIN(SalesmanId) FROM dbo.SalesmanStockBalance
WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND SalesmanId>0 AND (StockQty>0 OR ReservedQty>0)
GROUP BY ItemId HAVING COUNT(*)=1", Connection))
            {
                command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                command.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) owners.Add(reader.GetInt64(0), reader.GetInt32(1));
            }
            return owners;
        }

        public DataTable Rules(int salesmanId)
        {
            using (var command = Command("dbo.POS_SalesmanEarningRules"))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public void DeleteRule(int salesmanId, int ruleId)
        {
            using (var command = Command("dbo.POS_SalesmanEarningRules"))
            {
                command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                command.Parameters.AddWithValue("@Operation", "DELETE");
                command.Parameters.AddWithValue("@RuleId", ruleId);
                command.ExecuteNonQuery();
            }
        }

        public void SaveRule(int salesmanId, long? itemId, int? categoryId, decimal commission, decimal incentive, bool active)
        {
            using (var command = Command("dbo.POS_SalesmanEarningRules"))
            {
                command.Parameters.AddWithValue("@SalesmanId", salesmanId);
                command.Parameters.AddWithValue("@Operation", "SAVE");
                command.Parameters.AddWithValue("@ItemId", (object)itemId ?? DBNull.Value);
                command.Parameters.AddWithValue("@CategoryId", (object)categoryId ?? DBNull.Value);
                command.Parameters.AddWithValue("@Commission", commission);
                command.Parameters.AddWithValue("@Incentive", incentive);
                command.Parameters.AddWithValue("@Active", active);
                command.ExecuteNonQuery();
            }
        }

        public long GetAdjustmentId(int number)
        {
            if (Connection.State != ConnectionState.Open) Connection.Open();
            using (var command = new SqlCommand(@"SELECT Id FROM dbo.StockAdjustmentMaster
WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND StockAdjustmentNo=@Number", Connection))
            {
                command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                command.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                command.Parameters.AddWithValue("@FinYearId", SessionContext.FinYearId);
                command.Parameters.AddWithValue("@Number", number);
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }

        public int GetAdjustmentNumber(long id)
        {
            if (Connection.State != ConnectionState.Open) Connection.Open();
            using (var command = new SqlCommand(@"SELECT StockAdjustmentNo FROM dbo.StockAdjustmentMaster
WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND Id=@Id", Connection))
            {
                command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                command.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                command.Parameters.AddWithValue("@FinYearId", SessionContext.FinYearId);
                command.Parameters.AddWithValue("@Id", id);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public Dictionary<int, int> GetSources(string kind, long document)
        {
            var result = new Dictionary<int, int>();
            if (!IsInstalled()) return result;
            using (var command = new SqlCommand(@"SELECT [LineNo],SalesmanId FROM dbo.SalesmanDocumentLine
WHERE CompanyId=@CompanyId AND BranchId=@BranchId AND FinYearId=@FinYearId AND SourceType=@Kind AND DocumentId=@Document", Connection))
            {
                command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                command.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                command.Parameters.AddWithValue("@FinYearId", SessionContext.FinYearId);
                command.Parameters.AddWithValue("@Kind", kind);
                command.Parameters.AddWithValue("@Document", document);
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) result[reader.GetInt32(0)] = reader.GetInt32(1);
            }
            return result;
        }

        // Called inside the existing company transaction, on its connection.
        public static void Lock(IDbConnection connection, IDbTransaction transaction)
        {
            if (Exists((SqlConnection)connection, (SqlTransaction)transaction))
                ExecuteStockCommand(connection, transaction, "dbo.POS_SalesmanLock");
        }

        public static void Validate(IDbConnection connection, IDbTransaction transaction)
        {
            if (Exists((SqlConnection)connection, (SqlTransaction)transaction))
                ExecuteStockCommand(connection, transaction, "dbo.POS_SalesmanValidateStock");
        }

        private static void ExecuteStockCommand(IDbConnection connection, IDbTransaction transaction, string procedure)
        {
            using (var command = new SqlCommand(procedure, (SqlConnection)connection, (SqlTransaction)transaction))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                command.ExecuteNonQuery();
            }
        }

        public static void PostDocument(IDbConnection connection, IDbTransaction transaction,
            string kind, long documentId, DataGridView grid = null, bool deleted = false, bool held = false)
        {
            var sources = new XElement("lines");
            if (grid != null && grid.Columns.Contains("StockSalesmanId"))
            {
                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (row.IsNewRow || !int.TryParse(Convert.ToString(row.Cells["StockSalesmanId"].Value), out int owner))
                        continue;

                    string lineColumn = grid.Columns.Contains("SlNO") ? "SlNO" : grid.Columns.Contains("No") ? "No" : null;
                    int line = kind != "RETURN" && lineColumn != null && int.TryParse(Convert.ToString(row.Cells[lineColumn].Value), out int parsed)
                        ? parsed : row.Index + 1;
                    sources.Add(new XElement("line", new XAttribute("line", line), new XAttribute("owner", owner)));
                }
            }

            if (!Exists((SqlConnection)connection, (SqlTransaction)transaction))
            {
                if (sources.Elements().Any(line => (int)line.Attribute("owner") > 0))
                    throw new InvalidOperationException("Salesman stock database is not installed.");
                return;
            }
            using (var command = new SqlCommand("dbo.POS_SalesmanPostDocument", (SqlConnection)connection, (SqlTransaction)transaction))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@CompanyId", SessionContext.CompanyId);
                command.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                command.Parameters.AddWithValue("@FinYearId", SessionContext.FinYearId);
                command.Parameters.AddWithValue("@UserId", SessionContext.UserId);
                command.Parameters.AddWithValue("@CounterId", SessionContext.CounterId);
                command.Parameters.AddWithValue("@SourceType", kind);
                command.Parameters.AddWithValue("@DocumentId", documentId);
                command.Parameters.Add("@Sources", SqlDbType.Xml).Value = sources.ToString(SaveOptions.DisableFormatting);
                command.Parameters.AddWithValue("@Delete", deleted);
                command.Parameters.AddWithValue("@Hold", held);
                command.ExecuteNonQuery();
            }
        }
    }
}
