using ModelClass.TransactionModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Xml.Linq;

namespace Repository.TransactionRepository
{
    public class SalesQuotationRepository : BaseRepostitory
    {
        public SQNextNoResult GetNextQuotationNo(int companyId, int branchId, int finYearId)
        {
            bool wasClosed = DataConnection.State != ConnectionState.Open;
            try
            {
                if (wasClosed) DataConnection.Open();
                using (var cmd = new SqlCommand(STOREDPROCEDURE.POS_SalesQuotation, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@_Operation", "GET_NEXT_NO");
                    cmd.Parameters.AddWithValue("@CompanyId", companyId);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@FinYearId", finYearId);

                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            int seq = r["NextSeq"] != DBNull.Value ? Convert.ToInt32(r["NextSeq"]) : 1;
                            string qNo = r["QuotationNo"] != DBNull.Value ? Convert.ToString(r["QuotationNo"]) : $"QT-{seq}";
                            return new SQNextNoResult { NextSeq = seq, QuotationNo = qNo };
                        }
                    }
                }
            }
            finally
            {
                if (wasClosed && DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }
            return new SQNextNoResult { NextSeq = 1, QuotationNo = "QT-1" };
        }

        public SQSaveResult SaveOrUpdate(SQMaster master, List<SQDetail> details, bool isUpdate)
        {
            if (master == null) throw new ArgumentNullException(nameof(master));
            if (details == null || details.Count == 0) throw new InvalidOperationException("Add at least one item to save the quotation.");

            var xml = new XElement("Details",
                BuildDetailElements(details)
            ).ToString(SaveOptions.DisableFormatting);

            bool wasClosed = DataConnection.State != ConnectionState.Open;
            try
            {
                if (wasClosed) DataConnection.Open();
                using (var cmd = new SqlCommand(STOREDPROCEDURE.POS_SalesQuotation, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@_Operation", isUpdate ? "UPDATE" : "SAVE");
                    cmd.Parameters.AddWithValue("@QuotationId", master.QuotationId);
                    cmd.Parameters.AddWithValue("@QuotationNo", (object)master.QuotationNo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@QuotationSeq", master.QuotationSeq);
                    cmd.Parameters.AddWithValue("@QuotationDate", master.QuotationDate);
                    cmd.Parameters.AddWithValue("@ValidUntilDate", master.ValidUntilDate);
                    cmd.Parameters.AddWithValue("@CustomerId", master.CustomerId);
                    cmd.Parameters.AddWithValue("@CustomerName", master.CustomerName ?? "");
                    cmd.Parameters.AddWithValue("@CustomerPhone", master.CustomerPhone ?? "");
                    cmd.Parameters.AddWithValue("@CustomerAddress", master.CustomerAddress ?? "");
                    cmd.Parameters.AddWithValue("@SalesmanId", master.SalesmanId);
                    cmd.Parameters.AddWithValue("@SalesmanName", master.SalesmanName ?? "");
                    cmd.Parameters.AddWithValue("@Paymode", master.Paymode ?? "CASH");
                    cmd.Parameters.AddWithValue("@TaxType", master.TaxType ?? "Incl");
                    cmd.Parameters.AddWithValue("@SubTotal", master.SubTotal);
                    cmd.Parameters.AddWithValue("@DiscountPer", master.DiscountPer);
                    cmd.Parameters.AddWithValue("@DiscountAmt", master.DiscountAmt);
                    cmd.Parameters.AddWithValue("@TaxAmt", master.TaxAmt);
                    cmd.Parameters.AddWithValue("@RoundOff", master.RoundOff);
                    cmd.Parameters.AddWithValue("@NetAmount", master.NetAmount);
                    cmd.Parameters.AddWithValue("@Remarks", master.Remarks ?? "");
                    cmd.Parameters.AddWithValue("@TermsAndConditions", master.TermsAndConditions ?? "");
                    cmd.Parameters.AddWithValue("@CompanyId", master.CompanyId);
                    cmd.Parameters.AddWithValue("@BranchId", master.BranchId);
                    cmd.Parameters.AddWithValue("@FinYearId", master.FinYearId);
                    cmd.Parameters.AddWithValue("@UserId", master.UserId);
                    cmd.Parameters.AddWithValue("@UserName", master.UserName ?? "");
                    cmd.Parameters.Add(new SqlParameter("@DetailsXml", SqlDbType.Xml) { Value = xml });

                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            int id = r["QuotationId"] != DBNull.Value ? Convert.ToInt32(r["QuotationId"]) : master.QuotationId;
                            string qNo = r["QuotationNo"] != DBNull.Value ? Convert.ToString(r["QuotationNo"]) : master.QuotationNo;
                            return new SQSaveResult { QuotationId = id, QuotationNo = qNo };
                        }
                    }
                }
            }
            finally
            {
                if (wasClosed && DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }

            return new SQSaveResult { QuotationId = master.QuotationId, QuotationNo = master.QuotationNo };
        }

        private static IEnumerable<XElement> BuildDetailElements(List<SQDetail> details)
        {
            int sl = 1;
            foreach (var d in details)
            {
                yield return new XElement("Item",
                    new XElement("SlNo", d.SlNo > 0 ? d.SlNo : sl),
                    new XElement("ItemId", d.ItemId),
                    new XElement("Barcode", d.Barcode ?? ""),
                    new XElement("ItemName", d.ItemName ?? ""),
                    new XElement("UnitId", d.UnitId),
                    new XElement("UnitName", d.UnitName ?? ""),
                    new XElement("Packing", d.Packing.ToString(CultureInfo.InvariantCulture)),
                    new XElement("Qty", d.Qty.ToString(CultureInfo.InvariantCulture)),
                    new XElement("Rate", d.Rate.ToString(CultureInfo.InvariantCulture)),
                    new XElement("Cost", d.Cost.ToString(CultureInfo.InvariantCulture)),
                    new XElement("DiscountPer", d.DiscountPer.ToString(CultureInfo.InvariantCulture)),
                    new XElement("DiscountAmt", d.DiscountAmt.ToString(CultureInfo.InvariantCulture)),
                    new XElement("TaxPer", d.TaxPer.ToString(CultureInfo.InvariantCulture)),
                    new XElement("TaxAmt", d.TaxAmt.ToString(CultureInfo.InvariantCulture)),
                    new XElement("LineTotal", d.LineTotal.ToString(CultureInfo.InvariantCulture))
                );
                sl++;
            }
        }

        public SQData GetById(int quotationId)
        {
            var data = new SQData();
            bool wasClosed = DataConnection.State != ConnectionState.Open;
            try
            {
                if (wasClosed) DataConnection.Open();
                using (var cmd = new SqlCommand(STOREDPROCEDURE.POS_SalesQuotation, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@_Operation", "GET_BY_ID");
                    cmd.Parameters.AddWithValue("@QuotationId", quotationId);

                    using (var adapter = new SqlDataAdapter(cmd))
                    {
                        var ds = new DataSet();
                        adapter.Fill(ds);
                        if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
                        {
                            DataRow r = ds.Tables[0].Rows[0];
                            data.Master = new SQMaster
                            {
                                QuotationId = SafeInt(r, "QuotationId"),
                                QuotationNo = SafeString(r, "QuotationNo"),
                                QuotationSeq = SafeInt(r, "QuotationSeq"),
                                QuotationDate = SafeDate(r, "QuotationDate"),
                                ValidUntilDate = SafeDate(r, "ValidUntilDate"),
                                CustomerId = SafeInt(r, "CustomerId"),
                                CustomerName = SafeString(r, "CustomerName"),
                                CustomerPhone = SafeString(r, "CustomerPhone"),
                                CustomerAddress = SafeString(r, "CustomerAddress"),
                                SalesmanId = SafeInt(r, "SalesmanId"),
                                SalesmanName = SafeString(r, "SalesmanName"),
                                Paymode = SafeString(r, "Paymode"),
                                TaxType = SafeString(r, "TaxType"),
                                SubTotal = SafeDecimal(r, "SubTotal"),
                                DiscountPer = SafeDecimal(r, "DiscountPer"),
                                DiscountAmt = SafeDecimal(r, "DiscountAmt"),
                                TaxAmt = SafeDecimal(r, "TaxAmt"),
                                RoundOff = SafeDecimal(r, "RoundOff"),
                                NetAmount = SafeDecimal(r, "NetAmount"),
                                Status = SafeString(r, "Status"),
                                EffectiveStatus = SafeString(r, "EffectiveStatus"),
                                ConvertedBillNo = r.Table.Columns.Contains("ConvertedBillNo") && r["ConvertedBillNo"] != DBNull.Value ? Convert.ToInt64(r["ConvertedBillNo"]) : (long?)null,
                                ConvertedDate = r.Table.Columns.Contains("ConvertedDate") && r["ConvertedDate"] != DBNull.Value ? Convert.ToDateTime(r["ConvertedDate"]) : (DateTime?)null,
                                Remarks = SafeString(r, "Remarks"),
                                TermsAndConditions = SafeString(r, "TermsAndConditions"),
                                CompanyId = SafeInt(r, "CompanyId"),
                                BranchId = SafeInt(r, "BranchId"),
                                FinYearId = SafeInt(r, "FinYearId"),
                                UserId = SafeInt(r, "UserId"),
                                UserName = SafeString(r, "UserName"),
                                CreatedDate = SafeDate(r, "CreatedDate")
                            };
                        }
                        if (ds.Tables.Count > 1)
                        {
                            foreach (DataRow r in ds.Tables[1].Rows)
                            {
                                data.Details.Add(new SQDetail
                                {
                                    QuotationDetailId = SafeInt(r, "QuotationDetailId"),
                                    QuotationId = SafeInt(r, "QuotationId"),
                                    SlNo = SafeInt(r, "SlNo"),
                                    ItemId = SafeInt(r, "ItemId"),
                                    Barcode = SafeString(r, "Barcode"),
                                    ItemName = SafeString(r, "ItemName"),
                                    UnitId = SafeInt(r, "UnitId"),
                                    UnitName = SafeString(r, "UnitName"),
                                    Packing = SafeDecimal(r, "Packing"),
                                    Qty = SafeDecimal(r, "Qty"),
                                    Rate = SafeDecimal(r, "Rate"),
                                    Cost = SafeDecimal(r, "Cost"),
                                    DiscountPer = SafeDecimal(r, "DiscountPer"),
                                    DiscountAmt = SafeDecimal(r, "DiscountAmt"),
                                    TaxPer = SafeDecimal(r, "TaxPer"),
                                    TaxAmt = SafeDecimal(r, "TaxAmt"),
                                    LineTotal = SafeDecimal(r, "LineTotal")
                                });
                            }
                        }
                    }
                }
            }
            finally
            {
                if (wasClosed && DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }
            return data;
        }

        public List<SQListItem> GetList(int companyId, int branchId, DateTime? fromDate = null, DateTime? toDate = null, string status = "All", string searchText = null)
        {
            var list = new List<SQListItem>();
            bool wasClosed = DataConnection.State != ConnectionState.Open;
            try
            {
                if (wasClosed) DataConnection.Open();
                using (var cmd = new SqlCommand(STOREDPROCEDURE.POS_SalesQuotation, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@_Operation", "LIST");
                    cmd.Parameters.AddWithValue("@CompanyId", companyId);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@FromDate", (object)fromDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ToDate", (object)toDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Status", string.IsNullOrWhiteSpace(status) ? "All" : status);
                    cmd.Parameters.AddWithValue("@SearchText", (object)searchText ?? DBNull.Value);

                    using (var adapter = new SqlDataAdapter(cmd))
                    {
                        var dt = new DataTable();
                        adapter.Fill(dt);
                        foreach (DataRow r in dt.Rows)
                        {
                            list.Add(new SQListItem
                            {
                                QuotationId = SafeInt(r, "QuotationId"),
                                QuotationNo = SafeString(r, "QuotationNo"),
                                QuotationSeq = SafeInt(r, "QuotationSeq"),
                                QuotationDate = SafeDate(r, "QuotationDate"),
                                ValidUntilDate = SafeDate(r, "ValidUntilDate"),
                                CustomerId = SafeInt(r, "CustomerId"),
                                CustomerName = SafeString(r, "CustomerName"),
                                CustomerPhone = SafeString(r, "CustomerPhone"),
                                SalesmanId = SafeInt(r, "SalesmanId"),
                                SalesmanName = SafeString(r, "SalesmanName"),
                                Paymode = SafeString(r, "Paymode"),
                                SubTotal = SafeDecimal(r, "SubTotal"),
                                DiscountAmt = SafeDecimal(r, "DiscountAmt"),
                                TaxAmt = SafeDecimal(r, "TaxAmt"),
                                NetAmount = SafeDecimal(r, "NetAmount"),
                                Status = SafeString(r, "Status"),
                                ConvertedBillNo = r.Table.Columns.Contains("ConvertedBillNo") && r["ConvertedBillNo"] != DBNull.Value ? Convert.ToInt64(r["ConvertedBillNo"]) : (long?)null,
                                ConvertedDate = r.Table.Columns.Contains("ConvertedDate") && r["ConvertedDate"] != DBNull.Value ? Convert.ToDateTime(r["ConvertedDate"]) : (DateTime?)null,
                                UserName = SafeString(r, "UserName"),
                                ItemCount = SafeInt(r, "ItemCount")
                            });
                        }
                    }
                }
            }
            finally
            {
                if (wasClosed && DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }
            return list;
        }

        public string GetCustomerPhone(int customerId)
        {
            if (customerId <= 0) return string.Empty;
            bool wasClosed = DataConnection.State != ConnectionState.Open;
            try
            {
                if (wasClosed) DataConnection.Open();
                using (var cmd = new SqlCommand(STOREDPROCEDURE.POS_SalesQuotation, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@_Operation", "GET_CUSTOMER_PHONE");
                    cmd.Parameters.AddWithValue("@CustomerId", customerId);
                    object val = cmd.ExecuteScalar();
                    return val != null && val != DBNull.Value ? Convert.ToString(val).Trim() : string.Empty;
                }
            }
            catch
            {
                return string.Empty;
            }
            finally
            {
                if (wasClosed && DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }
        }

        public void Delete(int quotationId)
        {
            ExecuteSimpleOp("DELETE", quotationId, null);
        }

        public void Cancel(int quotationId)
        {
            ExecuteSimpleOp("CANCEL", quotationId, null);
        }

        public void Reopen(int quotationId)
        {
            ExecuteSimpleOp("REOPEN", quotationId, null);
        }

        public void MarkAsConverted(int quotationId, long billNo)
        {
            ExecuteSimpleOp("MARK_CONVERTED", quotationId, billNo);
        }

        public void UnconvertByBillNo(long billNo)
        {
            ExecuteSimpleOp("UNCONVERT_BY_BILL", 0, billNo);
        }

        private void ExecuteSimpleOp(string op, int quotationId, long? billNo)
        {
            bool wasClosed = DataConnection.State != ConnectionState.Open;
            try
            {
                if (wasClosed) DataConnection.Open();
                using (var cmd = new SqlCommand(STOREDPROCEDURE.POS_SalesQuotation, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@_Operation", op);
                    cmd.Parameters.AddWithValue("@QuotationId", quotationId);
                    if (billNo.HasValue)
                        cmd.Parameters.AddWithValue("@ConvertedBillNo", billNo.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                if (wasClosed && DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }
        }

        private static int SafeInt(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToInt32(r[col]) : 0;

        private static decimal SafeDecimal(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDecimal(r[col]) : 0m;

        private static string SafeString(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) : string.Empty;

        private static DateTime SafeDate(DataRow r, string col) =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDateTime(r[col]) : DateTime.Now;
    }
}
