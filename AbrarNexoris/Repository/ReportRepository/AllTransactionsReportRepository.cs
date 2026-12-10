using ModelClass.Report;
using System;
using System.Data;
using System.Data.SqlClient;

namespace Repository.ReportRepository
{
    public class AllTransactionsReportRepository : BaseRepostitory
    {
        public AllTransactionsReportResult GetAllTransactions(AllTransactionsFilter filter)
        {
            var result = new AllTransactionsReportResult();

            try
            {
                if (DataConnection.State != ConnectionState.Open)
                    DataConnection.Open();

                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._POS_AllTransactionsReport, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.CommandTimeout = 60;
                    cmd.Parameters.AddWithValue("@CompanyId", filter.CompanyId);
                    cmd.Parameters.AddWithValue("@BranchId", filter.BranchId);
                    cmd.Parameters.AddWithValue("@FinYearId", filter.FinYearId);
                    cmd.Parameters.AddWithValue("@FromDate", filter.FromDate.Date);
                    cmd.Parameters.AddWithValue("@ToDate", filter.ToDate.Date);

                    using (SqlDataAdapter adapt = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapt.Fill(dt);

                        long sl = 0;
                        foreach (DataRow row in dt.Rows)
                        {
                            sl++;
                            result.Details.Add(new AllTransactionDetailRow
                            {
                                SlNo = sl,
                                CategoryKey = ReadString(row, "CategoryKey"),
                                TransactionType = ReadString(row, "TransactionType"),
                                TxDate = ReadDate(row, "TxDate"),
                                RefNo = ReadString(row, "RefNo"),
                                PartyOrLedger = ReadString(row, "PartyOrLedger"),
                                PaymentMode = ReadString(row, "PaymentMode"),
                                SubTotal = ReadDecimal(row, "SubTotal"),
                                TaxAmount = ReadDecimal(row, "TaxAmount"),
                                DiscountAmount = ReadDecimal(row, "DiscountAmount"),
                                NetAmount = ReadDecimal(row, "NetAmount"),
                                InflowAmount = ReadDecimal(row, "InflowAmount"),
                                OutflowAmount = ReadDecimal(row, "OutflowAmount"),
                                Remarks = ReadString(row, "Remarks"),
                                UserName = ReadString(row, "UserName")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error retrieving all transactions report: " + ex.Message, ex);
            }
            finally
            {
                if (DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }

            return result;
        }

        private static string ReadString(DataRow row, string col) =>
            row[col] == DBNull.Value ? string.Empty : row[col].ToString();

        private static decimal ReadDecimal(DataRow row, string col) =>
            row[col] == DBNull.Value ? 0M : Convert.ToDecimal(row[col]);

        private static DateTime ReadDate(DataRow row, string col) =>
            row[col] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(row[col]);
    }
}
