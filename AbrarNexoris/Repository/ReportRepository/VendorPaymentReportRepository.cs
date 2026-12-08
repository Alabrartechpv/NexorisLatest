using ModelClass;
using ModelClass.Report;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace Repository.ReportRepository
{
    public class VendorPaymentReportRepository : BaseRepostitory
    {
        private readonly Dropdowns _dropdowns;

        public VendorPaymentReportRepository()
        {
            _dropdowns = new Dropdowns();
        }

        public List<VendorPaymentReportRow> GetReport(VendorPaymentReportFilter filter)
        {
            if (filter == null)
                throw new ArgumentNullException(nameof(filter));

            List<VendorPaymentReportRow> rows = new List<VendorPaymentReportRow>();
            Dictionary<int, string> paymodeLookup = GetPaymodeLookup();

            try
            {
                if (DataConnection.State != ConnectionState.Open)
                    DataConnection.Open();

                using (SqlCommand cmd = new SqlCommand(STOREDPROCEDURE._VendorPaymentReport, (SqlConnection)DataConnection))
                {
                    int companyId = filter.CompanyId > 0 ? filter.CompanyId : GetContextValue(SessionContext.CompanyId, DataBase.CompanyId);
                    int branchId = filter.BranchId > 0 ? filter.BranchId : GetContextValue(SessionContext.BranchId, DataBase.BranchId);

                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@CompanyId", SqlDbType.Int).Value = companyId;
                    cmd.Parameters.Add("@BranchId", SqlDbType.Int).Value = branchId;
                    cmd.Parameters.Add("@FromDate", SqlDbType.Date).Value = filter.FromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.Date).Value = filter.ToDate.Date;
                    cmd.Parameters.Add("@VendorLedgerId", SqlDbType.Int).Value = filter.VendorLedgerId;

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        foreach (DataRow row in table.Rows)
                        {
                            rows.Add(new VendorPaymentReportRow
                            {
                                PaymentMasterId = ToInt(row, "PaymentMasterId"),
                                BranchId = ToInt(row, "BranchId"),
                                VoucherId = ToInt(row, "VoucherId"),
                                VoucherDate = ToDateTime(row, "VoucherDate"),
                                VendorLedgerId = ToInt(row, "VendorLedgerId"),
                                PaymentMethodId = ToInt(row, "PaymentMethodId"),
                                VendorName = ToString(row, "VendorName"),
                                PurchaseNo = ToLong(row, "PurchaseNo"),
                                Amount = ToDecimal(row, "Amount"),
                                Balance = ToDecimal(row, "Balance"),
                                PaymentMode = ResolvePaymentMode(ToString(row, "PaymentMode"), ToInt(row, "PaymentMethodId"), paymodeLookup),
                                Remark = ToString(row, "Remark"),
                                Status = ToString(row, "Status"),
                                PaymentReference = ToString(row, "PaymentReference")
                            });
                        }
                    }
                    if (rows.Count > 0)
                    {
                        cmd.CommandType = CommandType.Text;
                        cmd.CommandText = @"
                            SELECT m.Id AS PaymentMasterId, m.PaymentAmount AS VoucherAmount,
                                   d.PaymentMasterId AS DetailMasterId, d.BillNo, d.BillDate,
                                   d.BillAmount, d.PayedAmount, d.PaymentAmount, d.BalanceAmount
                            FROM dbo.VendorPaymentMaster m
                            LEFT JOIN dbo.VendorPaymentDetails d ON d.PaymentMasterId = m.Id
                                AND ISNULL(d.CancelFlag, 0) = 0
                            WHERE ISNULL(m.CancelFlag, 0) = 0
                                AND (@CompanyId = 0 OR m.CompanyId = @CompanyId)
                                AND (@BranchId = 0 OR m.BranchId = @BranchId)
                                AND CAST(ISNULL(m.VoucherDate, GETDATE()) AS date) BETWEEN @FromDate AND @ToDate
                                AND (@VendorLedgerId = 0 OR m.VendorLedgerId = @VendorLedgerId)
                            ORDER BY d.BillDate, d.BillNo";
                        using (var adapter = new SqlDataAdapter(cmd))
                        using (var details = new DataTable())
                        {
                            adapter.Fill(details);
                            rows = GroupPaymentRows(rows, details);
                        }
                    }
                }
            }
            finally
            {
                if (DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }

            return rows;
        }

        private static List<VendorPaymentReportRow> GroupPaymentRows(List<VendorPaymentReportRow> rows, DataTable details)
        {
            var detailsByPayment = details.Rows.Cast<DataRow>().ToLookup(row => ToInt(row, "PaymentMasterId"));
            var payments = new List<VendorPaymentReportRow>();
            foreach (var group in rows.GroupBy(row => row.PaymentMasterId))
            {
                var savedRows = detailsByPayment[group.Key].ToList();
                if (group.Key <= 0)
                {
                    payments.AddRange(group);
                    continue;
                }
                if (savedRows.Count == 0)
                    continue;

                var header = group.First();
                header.Balance = group.GroupBy(row => row.PurchaseNo).Sum(bill => bill.First().Balance);
                if (group.Select(row => row.PurchaseNo).Distinct().Skip(1).Any())
                    header.PurchaseNo = 0;

                // The report rows are bill-level. Use the voucher's saved total once.
                header.Amount = ToDecimal(savedRows[0], "VoucherAmount");
                header.Status = header.Balance > 0m ? "Open" : "Closed";
                header.PaymentDetails = savedRows.Where(row => !row.IsNull("DetailMasterId"))
                    .Select(row => new VendorPaymentReportDetail
                    {
                        BillNo = ToString(row, "BillNo"),
                        BillDate = row.IsNull("BillDate") ? (DateTime?)null : ToDateTime(row, "BillDate"),
                        BillAmount = ToDecimal(row, "BillAmount"),
                        PreviouslyPaid = ToDecimal(row, "PayedAmount"),
                        PaymentAmount = ToDecimal(row, "PaymentAmount"),
                        BalanceAmount = ToDecimal(row, "BalanceAmount")
                    }).ToList();
                payments.Add(header);
            }

            return payments;
        }

        private Dictionary<int, string> GetPaymodeLookup()
        {
            try
            {
                PaymodeDDlGrid paymodes = _dropdowns.GetPaymode();
                return paymodes.List?
                    .Where(x => x != null && x.PayModeID > 0)
                    .GroupBy(x => x.PayModeID)
                    .ToDictionary(x => x.Key, x => x.First().PayModeName ?? string.Empty)
                    ?? new Dictionary<int, string>();
            }
            catch
            {
                return new Dictionary<int, string>();
            }
        }

        private static string ResolvePaymentMode(string paymentMode, int paymentMethodId, Dictionary<int, string> paymodeLookup)
        {
            if (!string.IsNullOrWhiteSpace(paymentMode))
                return paymentMode;

            if (paymentMethodId > 0 && paymodeLookup != null && paymodeLookup.TryGetValue(paymentMethodId, out string paymodeName))
                return paymodeName ?? string.Empty;

            return string.Empty;
        }

        public List<VendorGridList> GetVendors()
        {
            VendorRepository vendorRepository = new VendorRepository();
            VendorDDLGrid data = vendorRepository.GetVendorDDL();

            if (data == null || data.List == null)
                return new List<VendorGridList>();

            return data.List
                .Where(x => x != null && x.LedgerID > 0)
                .OrderBy(x => x.LedgerName)
                .ToList();
        }

        private static int ToInt(DataRow row, string columnName)
        {
            return row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
                ? Convert.ToInt32(row[columnName])
                : 0;
        }

        private static long ToLong(DataRow row, string columnName)
        {
            return long.TryParse(ToString(row, columnName), out long value) ? value : 0L;
        }

        private static decimal ToDecimal(DataRow row, string columnName)
        {
            return row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
                ? Convert.ToDecimal(row[columnName])
                : 0m;
        }

        private static DateTime ToDateTime(DataRow row, string columnName)
        {
            return row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
                ? Convert.ToDateTime(row[columnName])
                : DateTime.MinValue;
        }

        private static string ToString(DataRow row, string columnName)
        {
            return row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
                ? Convert.ToString(row[columnName])
                : string.Empty;
        }
    }
}
