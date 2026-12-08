using System;
using System.Data;
using System.Data.SqlClient;
using ModelClass;

namespace Repository.ReportRepository
{
    public sealed class GeneralReceiptReportRepository : BaseRepostitory
    {
        public DataSet GetReport(DateTime? fromDate, DateTime? toDate, bool includeCancelled)
        {
            using (var command = new SqlCommand(STOREDPROCEDURE.POS_GeneralReceiptReport, (SqlConnection)DataConnection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.CommandTimeout = 120;
                command.Parameters.Add("@CompanyId", SqlDbType.Int).Value = GetContextValue(SessionContext.CompanyId, DataBase.CompanyId, 0);
                command.Parameters.Add("@BranchId", SqlDbType.Int).Value = GetContextValue(SessionContext.BranchId, DataBase.BranchId, 0);
                command.Parameters.Add("@FromDate", SqlDbType.Date).Value = (object)fromDate?.Date ?? DBNull.Value;
                command.Parameters.Add("@ToDate", SqlDbType.Date).Value = (object)toDate?.Date ?? DBNull.Value;
                command.Parameters.Add("@IncludeCancelled", SqlDbType.Bit).Value = includeCancelled;

                var result = new DataSet();
                try
                {
                    adapter.Fill(result);
                    result.Relations.Add("Receipt Details", result.Tables[0].Columns["ReportKey"],
                        result.Tables[1].Columns["ReportKey"]);
                    return result;
                }
                catch
                {
                    result.Dispose();
                    throw;
                }
            }
        }
    }
}
