using System;
using System.Data;
using System.Data.SqlClient;
using ModelClass;

namespace Repository.ReportRepository
{
    public sealed class ActivityReportRepository : BaseRepostitory
    {
        public DataSet GetFilters()
        {
            return Read(STOREDPROCEDURE.POS_ActivityReportFilters);
        }

        public DataSet GetActivity(DateTime from, DateTime to, int? branchId, string user, string counter,
            string category, string search, string action, bool asOfNow)
        {
            return Read(STOREDPROCEDURE.POS_ActivityReport, parameters =>
            {
                parameters.Add("@FromDate", SqlDbType.Date).Value = from.Date;
                parameters.Add("@ToDate", SqlDbType.Date).Value = to.Date;
                parameters.Add("@BranchId", SqlDbType.Int).Value = (object)branchId ?? DBNull.Value;
                AddOptionalText(parameters, "@UserName", 128, user);
                AddOptionalText(parameters, "@CounterName", 128, counter);
                AddOptionalText(parameters, "@Category", 24, category);
                AddOptionalText(parameters, "@Search", 200, search);
                AddOptionalText(parameters, "@ActionType", 100, action);
                parameters.Add("@AsOfNow", SqlDbType.Bit).Value = asOfNow;
                parameters.Add("@IncludeGroupedDetails", SqlDbType.Bit).Value = true;
                parameters.Add("@CompactSnapshots", SqlDbType.Bit).Value = true;
            });
        }

        public int? GetLoggedItemId(string itemNumber, int branchId, int finYearId, DateTime activityDate)
        {
            EnsureAdministrator();

            using (var command = new SqlCommand(@"
SELECT CASE WHEN COUNT(DISTINCT ItemId) = 1 THEN MIN(ItemId) END
FROM dbo.ItemActivityLog
WHERE CompanyId = @CompanyId AND BranchId = @BranchId AND FinYearId = @FinYearId
  AND ItemNo = @ItemNo AND CreatedOn = @CreatedOn;", (SqlConnection)DataConnection))
            {
                command.Parameters.Add("@CompanyId", SqlDbType.Int).Value = SessionContext.CompanyId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                command.Parameters.Add("@FinYearId", SqlDbType.Int).Value = finYearId;
                command.Parameters.Add("@ItemNo", SqlDbType.NVarChar, 100).Value = itemNumber;
                command.Parameters.Add("@CreatedOn", SqlDbType.DateTime).Value = activityDate;
                DataConnection.Open();
                object result = command.ExecuteScalar();
                return result == null || result == DBNull.Value ? (int?)null : Convert.ToInt32(result);
            }
        }

        public int? GetPurchaseId(int purchaseNo, int branchId, int finYearId)
        {
            EnsureAdministrator();

            using (var command = new SqlCommand(@"
SELECT CASE WHEN COUNT(*) = 1 THEN MIN(Pid) END
FROM dbo.PMaster
WHERE CompanyId = @CompanyId AND BranchId = @BranchId AND FinYearId = @FinYearId
  AND PurchaseNo = @PurchaseNo;", (SqlConnection)DataConnection))
            {
                command.Parameters.Add("@CompanyId", SqlDbType.Int).Value = SessionContext.CompanyId;
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                command.Parameters.Add("@FinYearId", SqlDbType.Int).Value = finYearId;
                command.Parameters.Add("@PurchaseNo", SqlDbType.Int).Value = purchaseNo;
                bool openConnection = DataConnection.State == ConnectionState.Closed;
                if (openConnection)
                    DataConnection.Open();

                try
                {
                    object result = command.ExecuteScalar();
                    return result == null || result == DBNull.Value ? (int?)null : Convert.ToInt32(result);
                }
                finally
                {
                    if (openConnection)
                        DataConnection.Close();
                }
            }
        }

        public DataTable GetDetails(int? branchId, int? finYearId, int? counterId, string module, string documentNo,
            string source, string action, DateTime activityDate)
        {
            using (DataSet result = Read(STOREDPROCEDURE.POS_ActivityReportDetails, parameters =>
            {
                parameters.Add("@BranchId", SqlDbType.Int).Value = (object)branchId ?? DBNull.Value;
                parameters.Add("@FinYearId", SqlDbType.Int).Value = (object)finYearId ?? DBNull.Value;
                parameters.Add("@CounterId", SqlDbType.Int).Value = (object)counterId ?? DBNull.Value;
                AddOptionalText(parameters, "@Module", 100, module);
                AddOptionalText(parameters, "@DocumentNo", 100, documentNo);
                AddOptionalText(parameters, "@Source", 128, source);
                AddOptionalText(parameters, "@ActionType", 100, action);
                var timestamp = parameters.Add("@ActivityDate", SqlDbType.DateTime2);
                timestamp.Scale = 3;
                timestamp.Value = activityDate;
            }))
            {
                return DetachRows(result);
            }
        }

        private static DataTable DetachRows(DataSet result)
        {
            DataTable rows = result.Tables[0];
            result.Tables.Remove(rows);
            return rows;
        }

        private DataSet Read(string procedure, Action<SqlParameterCollection> addFilters = null)
        {
            EnsureAdministrator();

            using (var command = new SqlCommand(procedure, (SqlConnection)DataConnection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.CommandTimeout = 120;
                command.Parameters.Add("@CompanyId", SqlDbType.Int).Value = SessionContext.CompanyId;
                addFilters?.Invoke(command.Parameters);

                var result = new DataSet();
                try
                {
                    adapter.Fill(result);
                    return result;
                }
                catch
                {
                    result.Dispose();
                    throw;
                }
            }
        }

        private static void EnsureAdministrator()
        {
            if (!SessionContext.IsAdmin || SessionContext.UserId <= 0 || SessionContext.CompanyId <= 0)
                throw new UnauthorizedAccessException("The Activity Report requires an administrator for the current company.");
        }

        private static void AddOptionalText(SqlParameterCollection parameters, string name, int length, string value)
        {
            parameters.Add(name, SqlDbType.NVarChar, length).Value =
                string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim();
        }
    }
}
