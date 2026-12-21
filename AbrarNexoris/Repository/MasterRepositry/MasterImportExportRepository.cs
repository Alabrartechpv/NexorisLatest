using ModelClass;
using ModelClass.Master;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace Repository.MasterRepositry
{
    public class MasterImportExportRepository : BaseRepostitory
    {
        public sealed class TableColumnDef
        {
            public string ColumnName { get; set; }
            public string Description { get; set; }
            public string DefaultExportName { get; set; }
            public bool IsRequired { get; set; }
        }

        public sealed class ExportColumnMapping
        {
            public string ColumnName { get; set; }
            public string ExportName { get; set; }
        }

        public sealed class ValidationSplitResult
        {
            public DataTable ValidTable { get; set; }
            public DataTable ProblemTable { get; set; }
            public List<ExcelImportRepository.ImportRow> ValidItemRows { get; set; } = new List<ExcelImportRepository.ImportRow>();
        }

        public List<TableColumnDef> GetColumnsForTable(string tableName)
        {
            switch ((tableName ?? "").ToUpperInvariant())
            {
                case "VENDOR":
                    return new List<TableColumnDef>
                    {
                        new TableColumnDef { ColumnName = "LedgerName", Description = "Vendor / Supplier Name (Required)", DefaultExportName = "VendorName", IsRequired = true },
                        new TableColumnDef { ColumnName = "Alias", Description = "Short / Alias Name", DefaultExportName = "Alias", IsRequired = false },
                        new TableColumnDef { ColumnName = "Phone", Description = "Phone / Mobile Number", DefaultExportName = "Phone", IsRequired = false },
                        new TableColumnDef { ColumnName = "Email", Description = "Email Address", DefaultExportName = "Email", IsRequired = false },
                        new TableColumnDef { ColumnName = "Address", Description = "Vendor Street Address", DefaultExportName = "Address", IsRequired = false },
                        new TableColumnDef { ColumnName = "OpnDebit", Description = "Opening Debit Balance", DefaultExportName = "OpnDebit", IsRequired = false },
                        new TableColumnDef { ColumnName = "OpnCredit", Description = "Opening Credit Balance (Payable)", DefaultExportName = "OpnCredit", IsRequired = false },
                        new TableColumnDef { ColumnName = "SSMNumber", Description = "Registration / SSM Number", DefaultExportName = "RegNo", IsRequired = false },
                        new TableColumnDef { ColumnName = "TINNumber", Description = "Tax / GST / TIN Number", DefaultExportName = "TaxNo", IsRequired = false },
                        new TableColumnDef { ColumnName = "CompanyName", Description = "Registered Company Name", DefaultExportName = "CompanyName", IsRequired = false },
                        new TableColumnDef { ColumnName = "CompanyTIN", Description = "Company TIN", DefaultExportName = "CompanyTIN", IsRequired = false },
                        new TableColumnDef { ColumnName = "CompanyMSICCode", Description = "Company MSIC / Industry Code", DefaultExportName = "CompanyMSIC", IsRequired = false },
                        new TableColumnDef { ColumnName = "CompanyEmail", Description = "Company Official Email", DefaultExportName = "CompanyEmail", IsRequired = false }
                    };

                case "CUSTOMER":
                    return new List<TableColumnDef>
                    {
                        new TableColumnDef { ColumnName = "LedgerName", Description = "Customer Name (Required)", DefaultExportName = "CustomerName", IsRequired = true },
                        new TableColumnDef { ColumnName = "AliasName", Description = "Short / Alias Name", DefaultExportName = "AliasName", IsRequired = false },
                        new TableColumnDef { ColumnName = "PriceLevel", Description = "Price Level (Retail, Wholesale, Credit, Card, Staff)", DefaultExportName = "PriceLevel", IsRequired = false },
                        new TableColumnDef { ColumnName = "Phone", Description = "Phone / Mobile Number", DefaultExportName = "Phone", IsRequired = false },
                        new TableColumnDef { ColumnName = "Email", Description = "Email Address", DefaultExportName = "Email", IsRequired = false },
                        new TableColumnDef { ColumnName = "Address", Description = "Customer Address", DefaultExportName = "Address", IsRequired = false },
                        new TableColumnDef { ColumnName = "OpenDebit", Description = "Opening Debit Balance (Receivable)", DefaultExportName = "OpenDebit", IsRequired = false },
                        new TableColumnDef { ColumnName = "OpenCredit", Description = "Opening Credit Balance (Advance)", DefaultExportName = "OpenCredit", IsRequired = false },
                        new TableColumnDef { ColumnName = "SSMNumber", Description = "Registration / SSM Number", DefaultExportName = "RegNo", IsRequired = false },
                        new TableColumnDef { ColumnName = "TINNumber", Description = "Tax / GST / TIN Number", DefaultExportName = "TaxNo", IsRequired = false },
                        new TableColumnDef { ColumnName = "CompanyName", Description = "Registered Company Name", DefaultExportName = "CompanyName", IsRequired = false },
                        new TableColumnDef { ColumnName = "CompanyTIN", Description = "Company TIN", DefaultExportName = "CompanyTIN", IsRequired = false },
                        new TableColumnDef { ColumnName = "CompanyMSICCode", Description = "Company MSIC Code", DefaultExportName = "CompanyMSIC", IsRequired = false },
                        new TableColumnDef { ColumnName = "CompanyEmail", Description = "Company Official Email", DefaultExportName = "CompanyEmail", IsRequired = false }
                    };

                default: // ITEM
                    return new List<TableColumnDef>
                    {
                        new TableColumnDef { ColumnName = "Barcode", Description = "Item Barcode (Required)", DefaultExportName = "Barcode", IsRequired = true },
                        new TableColumnDef { ColumnName = "Description", Description = "Item Description / Name (Required)", DefaultExportName = "Description", IsRequired = true },
                        new TableColumnDef { ColumnName = "ItemType", Description = "Item Type (Stock Item, Service Item, etc.)", DefaultExportName = "ItemType", IsRequired = false },
                        new TableColumnDef { ColumnName = "Category", Description = "Item Category Name", DefaultExportName = "Category", IsRequired = false },
                        new TableColumnDef { ColumnName = "Brand", Description = "Brand Name", DefaultExportName = "Brand", IsRequired = false },
                        new TableColumnDef { ColumnName = "Group", Description = "Item Group Name", DefaultExportName = "Group", IsRequired = false },
                        new TableColumnDef { ColumnName = "Unit", Description = "Base Unit / UOM (PCS, KG, BOX)", DefaultExportName = "Unit", IsRequired = false },
                        new TableColumnDef { ColumnName = "Packing", Description = "Packing Multiplier (Default 1)", DefaultExportName = "Packing", IsRequired = false },
                        new TableColumnDef { ColumnName = "Cost", Description = "Unit Cost Price", DefaultExportName = "Cost", IsRequired = false },
                        new TableColumnDef { ColumnName = "RetailPrice", Description = "Selling / Retail Price", DefaultExportName = "RetailPrice", IsRequired = false },
                        new TableColumnDef { ColumnName = "WholeSalePrice", Description = "Wholesale Price", DefaultExportName = "WholeSalePrice", IsRequired = false },
                        new TableColumnDef { ColumnName = "MRP", Description = "Maximum Retail Price (MRP)", DefaultExportName = "MRP", IsRequired = false },
                        new TableColumnDef { ColumnName = "CardPrice", Description = "Card Price", DefaultExportName = "CardPrice", IsRequired = false },
                        new TableColumnDef { ColumnName = "CreditPrice", Description = "Credit Price", DefaultExportName = "CreditPrice", IsRequired = false },
                        new TableColumnDef { ColumnName = "StaffPrice", Description = "Staff Price", DefaultExportName = "StaffPrice", IsRequired = false },
                        new TableColumnDef { ColumnName = "MinPrice", Description = "Minimum Selling Price", DefaultExportName = "MinPrice", IsRequired = false },
                        new TableColumnDef { ColumnName = "OpnStk", Description = "Opening Stock Quantity", DefaultExportName = "OpnStk", IsRequired = false },
                        new TableColumnDef { ColumnName = "ReOrder", Description = "Re-order Level Quantity", DefaultExportName = "ReOrder", IsRequired = false },
                        new TableColumnDef { ColumnName = "TaxType", Description = "Tax Type (GST, VAT, Exempt)", DefaultExportName = "TaxType", IsRequired = false },
                        new TableColumnDef { ColumnName = "TaxPer", Description = "Tax Percentage (%)", DefaultExportName = "TaxPer", IsRequired = false },
                        new TableColumnDef { ColumnName = "HSNCode", Description = "HSN / SAC Code", DefaultExportName = "HSNCode", IsRequired = false },
                        new TableColumnDef { ColumnName = "OrderCycleDays", Description = "Order Cycle Days", DefaultExportName = "OrderCycleDays", IsRequired = false },
                        new TableColumnDef { ColumnName = "BoxQty", Description = "Box Quantity", DefaultExportName = "BoxQty", IsRequired = false },
                        new TableColumnDef { ColumnName = "Perishable", Description = "Perishable Flag (Y/N)", DefaultExportName = "Perishable", IsRequired = false }
                    };
            }
        }

        public DataTable GetSampleTable(string tableName)
        {
            var dt = new DataTable(tableName);
            var cols = GetColumnsForTable(tableName);
            foreach (var c in cols)
                dt.Columns.Add(c.ColumnName, typeof(string));

            if (string.Equals(tableName, "VENDOR", StringComparison.OrdinalIgnoreCase))
            {
                dt.Rows.Add("ABC Traders", "ABC", "9876543210", "abc@example.com", "123 Market Road", "0", "5000", "REG-101", "GSTIN1234", "ABC Traders Pvt Ltd", "TIN-101", "4690", "accounts@example.com");
            }
            else if (string.Equals(tableName, "CUSTOMER", StringComparison.OrdinalIgnoreCase))
            {
                dt.Rows.Add("Walk-in VIP Customer", "VIP", "Retail", "9876500001", "vip@example.com", "45 Main Street", "1200", "0", "", "", "", "", "", "");
            }
            else
            {
                dt.Rows.Add("8901234567890", "Sample Product 1", "Stock Item", "General", "Default", "General", "PCS", "1", "80.00", "100.00", "95.00", "110.00", "98.00", "98.00", "90.00", "85.00", "10", "5", "GST", "18", "3926", "7", "1", "N");
            }

            return dt;
        }

        public ValidationSplitResult ValidatePartyTable(string tableName, DataTable sourceTable, bool isDuplicateMerge)
        {
            var res = new ValidationSplitResult
            {
                ValidTable = sourceTable.Clone(),
                ProblemTable = sourceTable.Clone()
            };

            if (!res.ValidTable.Columns.Contains("RowNo"))
                res.ValidTable.Columns.Add("RowNo", typeof(int)).SetOrdinal(0);
            if (!res.ProblemTable.Columns.Contains("RowNo"))
                res.ProblemTable.Columns.Add("RowNo", typeof(int)).SetOrdinal(0);
            if (!res.ProblemTable.Columns.Contains("ProblemReason"))
                res.ProblemTable.Columns.Add("ProblemReason", typeof(string)).SetOrdinal(1);

            bool isVendor = string.Equals(tableName, "VENDOR", StringComparison.OrdinalIgnoreCase);
            int groupId = isVendor ? 17 : 16;
            HashSet<string> existingNames = GetExistingLedgerNames(groupId);
            HashSet<string> seenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int rowNo = 0;
            foreach (DataRow src in sourceTable.Rows)
            {
                rowNo++;
                string name = GetCell(src, "LedgerName", "VendorName", "CustomerName", "Name").Trim();
                string debitStr = GetCell(src, "OpnDebit", "OpenDebit");
                string creditStr = GetCell(src, "OpnCredit", "OpenCredit");

                var errors = new List<string>();
                if (string.IsNullOrWhiteSpace(name))
                    errors.Add("Missing required Name (LedgerName).");
                else if (!seenInFile.Add(name))
                    errors.Add($"Duplicate '{name}' in Excel file.");
                else if (!isDuplicateMerge && existingNames.Contains(name))
                    errors.Add($"'{name}' already exists in database (Duplicate=Skip).");

                if (!string.IsNullOrWhiteSpace(debitStr) && !decimal.TryParse(debitStr, out _))
                    errors.Add($"Invalid OpnDebit '{debitStr}'.");
                if (!string.IsNullOrWhiteSpace(creditStr) && !decimal.TryParse(creditStr, out _))
                    errors.Add($"Invalid OpnCredit '{creditStr}'.");

                if (errors.Count > 0)
                {
                    DataRow pRow = res.ProblemTable.NewRow();
                    pRow["RowNo"] = rowNo;
                    pRow["ProblemReason"] = string.Join(" | ", errors);
                    foreach (DataColumn c in sourceTable.Columns)
                        pRow[c.ColumnName] = src[c.ColumnName];
                    res.ProblemTable.Rows.Add(pRow);
                }
                else
                {
                    DataRow vRow = res.ValidTable.NewRow();
                    vRow["RowNo"] = rowNo;
                    foreach (DataColumn c in sourceTable.Columns)
                        vRow[c.ColumnName] = src[c.ColumnName];
                    res.ValidTable.Rows.Add(vRow);
                }
            }

            return res;
        }

        public sealed class PartyImportResult
        {
            public int SuccessCount { get; set; }
            public int SkippedCount { get; set; }
            public List<string> Errors { get; set; } = new List<string>();
        }

        public PartyImportResult ImportParties(string tableName, DataTable validTable)
        {
            bool isVendor = string.Equals(tableName, "VENDOR", StringComparison.OrdinalIgnoreCase);
            int groupId = isVendor ? 17 : 16;
            HashSet<string> existingNames = GetExistingLedgerNames(groupId);
            int success = 0, skipped = 0;
            var errors = new List<string>();

            var vendorRepo = isVendor ? new VendorRepository() : null;
            var custRepo = !isVendor ? new CustomerRepositoty() : null;

            foreach (DataRow r in validTable.Rows)
            {
                string name = GetCell(r, "LedgerName", "VendorName", "CustomerName", "Name").Trim();
                if (string.IsNullOrWhiteSpace(name)) { skipped++; continue; }

                if (existingNames.Contains(name))
                {
                    skipped++;
                    continue;
                }

                decimal.TryParse(GetCell(r, "OpnDebit", "OpenDebit"), out decimal opnDebit);
                decimal.TryParse(GetCell(r, "OpnCredit", "OpenCredit"), out decimal opnCredit);

                try
                {
                    if (isVendor)
                    {
                        var vendor = new ClsVendors
                        {
                            CompanyId = SessionContext.CompanyId,
                            BranchId = SessionContext.BranchId,
                            LedgerId = 0,
                            LedgerName = name,
                            Alias = GetCell(r, "Alias", "AliasName"),
                            OpnDebit = opnDebit,
                            OpnCredit = opnCredit,
                            SSMNumber = GetCell(r, "SSMNumber", "RegNo"),
                            TINNumber = GetCell(r, "TINNumber", "TaxNo"),
                            CompanyName = GetCell(r, "CompanyName"),
                            CompanyTIN = GetCell(r, "CompanyTIN"),
                            CompanyMSICCode = GetCell(r, "CompanyMSICCode", "CompanyMSIC"),
                            CompanyEmail = GetCell(r, "CompanyEmail"),
                            Description = "Imported Vendor",
                            Notes = "Imported via Excel",
                            _Operation = "GENERATELEDGER"
                        };
                        var addr = new VendorAddress
                        {
                            Email = GetCell(r, "Email"),
                            Phone = GetCell(r, "Phone"),
                            Address = GetCell(r, "Address"),
                            SSMNumber = vendor.SSMNumber,
                            TINNumber = vendor.TINNumber,
                            CompanyName = vendor.CompanyName,
                            CompanyTIN = vendor.CompanyTIN,
                            CompanyMSICCode = vendor.CompanyMSICCode,
                            CompanyEmail = vendor.CompanyEmail
                        };
                        vendorRepo.SaveVendor(vendor, addr);
                    }
                    else
                    {
                        string priceLevel = GetCell(r, "PriceLevel");
                        if (string.IsNullOrWhiteSpace(priceLevel)) priceLevel = "Retail";

                        var customer = new ClsCustomers
                        {
                            CompanyId = SessionContext.CompanyId,
                            BranchId = SessionContext.BranchId,
                            LedgerId = 0,
                            LedgerName = name,
                            AliasName = GetCell(r, "AliasName", "Alias"),
                            PriceLevel = priceLevel,
                            OpenDebit = opnDebit,
                            OpenCredit = opnCredit,
                            SSMNumber = GetCell(r, "SSMNumber", "RegNo"),
                            TINNumber = GetCell(r, "TINNumber", "TaxNo"),
                            CompanyName = GetCell(r, "CompanyName"),
                            CompanyTIN = GetCell(r, "CompanyTIN"),
                            CompanyMSICCode = GetCell(r, "CompanyMSICCode", "CompanyMSIC"),
                            CompanyEmail = GetCell(r, "CompanyEmail"),
                            Description = "Imported Customer",
                            Notes = "Imported via Excel",
                            _Operation = "GENERATELEDGER"
                        };
                        var addr = new CustomerAddress
                        {
                            Email = GetCell(r, "Email"),
                            Phone = GetCell(r, "Phone"),
                            Address = GetCell(r, "Address"),
                            SSMNumber = customer.SSMNumber,
                            TINNumber = customer.TINNumber,
                            CompanyName = customer.CompanyName,
                            CompanyTIN = customer.CompanyTIN,
                            CompanyMSICCode = customer.CompanyMSICCode,
                            CompanyEmail = customer.CompanyEmail
                        };
                        custRepo.SaveCustomer(customer, addr);
                    }

                    existingNames.Add(name);
                    success++;
                }
                catch (Exception ex)
                {
                    errors.Add($"Row '{name}': {ex.Message}");
                }
            }

            return new PartyImportResult
            {
                SuccessCount = success,
                SkippedCount = skipped,
                Errors = errors
            };
        }

        public DataTable GetExportData(string tableName, string itemTypeFilter, List<ExportColumnMapping> selectedColumns)
        {
            if (selectedColumns == null || selectedColumns.Count == 0)
                return new DataTable();

            DataTable raw = new DataTable();
            string sql;
            int branchId = SessionContext.BranchId;

            if (string.Equals(tableName, "VENDOR", StringComparison.OrdinalIgnoreCase))
            {
                sql = @"
SELECT
    ISNULL(lm.LedgerName, '') AS LedgerName,
    ISNULL(lm.Alias, '') AS Alias,
    ISNULL(vm.Phone, '') AS Phone,
    ISNULL(vm.EmailId, '') AS Email,
    ISNULL(vm.Address1, '') AS Address,
    CAST(ISNULL(lm.OpnDebit, 0) AS decimal(18,2)) AS OpnDebit,
    CAST(ISNULL(lm.OpnCredit, 0) AS decimal(18,2)) AS OpnCredit,
    ISNULL(vm.RegNo, '') AS SSMNumber,
    ISNULL(vm.TaxNo, '') AS TINNumber,
    ISNULL(vm.Name, '') AS CompanyName,
    '' AS CompanyTIN,
    '' AS CompanyMSICCode,
    ISNULL(vm.EmailId, '') AS CompanyEmail
FROM dbo.LedgerMaster lm WITH (NOLOCK)
LEFT JOIN dbo.VendorMaster vm WITH (NOLOCK) ON vm.LedgerId = lm.LedgerID
WHERE lm.GroupID = 17
  AND ISNULL(lm.IsDelete, 0) = 0
  AND (@BranchId = 0 OR lm.BranchID = @BranchId)
ORDER BY lm.LedgerName;";
            }
            else if (string.Equals(tableName, "CUSTOMER", StringComparison.OrdinalIgnoreCase))
            {
                sql = @"
SELECT
    ISNULL(lm.LedgerName, '') AS LedgerName,
    ISNULL(lm.Alias, '') AS AliasName,
    ISNULL(lm.PriceLevel, 'Retail') AS PriceLevel,
    '' AS Phone,
    '' AS Email,
    '' AS Address,
    CAST(ISNULL(lm.OpnDebit, 0) AS decimal(18,2)) AS OpenDebit,
    CAST(ISNULL(lm.OpnCredit, 0) AS decimal(18,2)) AS OpenCredit,
    '' AS SSMNumber,
    '' AS TINNumber,
    '' AS CompanyName,
    '' AS CompanyTIN,
    '' AS CompanyMSICCode,
    '' AS CompanyEmail
FROM dbo.LedgerMaster lm WITH (NOLOCK)
WHERE lm.GroupID = 16
  AND ISNULL(lm.IsDelete, 0) = 0
  AND (@BranchId = 0 OR lm.BranchID = @BranchId)
ORDER BY lm.LedgerName;";
            }
            else
            {
                sql = @"
SELECT
    ISNULL(ps.BarCode, im.BarCode) AS Barcode,
    ISNULL(im.Description, '') AS Description,
    ISNULL(it.ItemType, '') AS ItemType,
    ISNULL(cm.CategoryName, '') AS Category,
    ISNULL(bm.BrandName, '') AS Brand,
    ISNULL(gm.GroupName, '') AS [Group],
    ISNULL(um.UnitName, ISNULL(ps.Unit, '')) AS Unit,
    CAST(ISNULL(ps.Packing, 1) AS decimal(18,4)) AS Packing,
    CAST(ISNULL(ps.Cost, 0) AS decimal(18,2)) AS Cost,
    CAST(ISNULL(ps.RetailPrice, 0) AS decimal(18,2)) AS RetailPrice,
    CAST(ISNULL(ps.WholeSalePrice, 0) AS decimal(18,2)) AS WholeSalePrice,
    CAST(ISNULL(ps.MRP, 0) AS decimal(18,2)) AS MRP,
    CAST(ISNULL(ps.CardPrice, 0) AS decimal(18,2)) AS CardPrice,
    CAST(ISNULL(ps.CreditPrice, 0) AS decimal(18,2)) AS CreditPrice,
    CAST(ISNULL(ps.StaffPrice, 0) AS decimal(18,2)) AS StaffPrice,
    CAST(ISNULL(ps.MinPrice, 0) AS decimal(18,2)) AS MinPrice,
    CAST(ISNULL(ps.OpnStk, 0) AS decimal(18,2)) AS OpnStk,
    CAST(ISNULL(ps.ReOrder, 0) AS decimal(18,2)) AS ReOrder,
    ISNULL(ps.TaxType, '') AS TaxType,
    CAST(ISNULL(ps.TaxPer, 0) AS decimal(18,2)) AS TaxPer,
    ISNULL(im.HSNCode, '') AS HSNCode,
    ISNULL(im.Order_Cycle_Days, 7) AS OrderCycleDays,
    CAST(ISNULL(im.Box_Quantity, 1) AS decimal(18,2)) AS BoxQty,
    CASE WHEN ISNULL(im.Is_Perishable, 0) = 1 THEN 'Y' ELSE 'N' END AS Perishable
FROM dbo.ItemMaster im WITH (NOLOCK)
LEFT JOIN dbo.PriceSettings ps WITH (NOLOCK) ON ps.ItemId = im.ItemId AND ps.BranchId = im.BranchId
LEFT JOIN dbo.ItemTypes it WITH (NOLOCK) ON it.Id = im.ItemTypeId
LEFT JOIN dbo.Category cm WITH (NOLOCK) ON cm.Id = im.CategoryId
LEFT JOIN dbo.Brands bm WITH (NOLOCK) ON bm.Id = im.BrandId
LEFT JOIN dbo.[Group] gm WITH (NOLOCK) ON gm.Id = im.GroupId
LEFT JOIN dbo.UnitMaster um WITH (NOLOCK) ON um.UnitID = ISNULL(ps.UnitId, im.BaseUnitId)
WHERE ISNULL(im.Hide, 0) = 0
  AND (@BranchId = 0 OR im.BranchId = @BranchId)
  AND (@ItemType = '' OR ISNULL(it.ItemType, '') = @ItemType)
ORDER BY im.Description, ps.Packing;";
            }

            try
            {
                if (DataConnection.State != ConnectionState.Open)
                    DataConnection.Open();

                using (SqlCommand cmd = new SqlCommand(sql, (SqlConnection)DataConnection))
                {
                    cmd.CommandType = CommandType.Text;
                    cmd.CommandTimeout = 60;
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    if (string.Equals(tableName, "ITEM", StringComparison.OrdinalIgnoreCase))
                    {
                        cmd.Parameters.AddWithValue("@ItemType", string.IsNullOrWhiteSpace(itemTypeFilter) || itemTypeFilter == "ALL" ? "" : itemTypeFilter);
                    }
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(raw);
                    }
                }
            }
            finally
            {
                if (DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }

            DataTable projected = new DataTable();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var col in selectedColumns)
            {
                string header = string.IsNullOrWhiteSpace(col.ExportName) ? col.ColumnName : col.ExportName.Trim();
                while (!usedNames.Add(header))
                    header += "_";
                projected.Columns.Add(header, typeof(string));
            }

            foreach (DataRow src in raw.Rows)
            {
                DataRow dst = projected.NewRow();
                for (int i = 0; i < selectedColumns.Count; i++)
                {
                    string srcCol = selectedColumns[i].ColumnName;
                    dst[i] = raw.Columns.Contains(srcCol) && src[srcCol] != DBNull.Value
                        ? Convert.ToString(src[srcCol])
                        : string.Empty;
                }
                projected.Rows.Add(dst);
            }

            return projected;
        }

        private HashSet<string> GetExistingLedgerNames(int groupId)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (DataConnection.State != ConnectionState.Open)
                    DataConnection.Open();

                using (SqlCommand cmd = new SqlCommand(
                    "SELECT LedgerName FROM dbo.LedgerMaster WITH (NOLOCK) WHERE GroupID = @GroupID AND ISNULL(IsDelete,0) = 0 AND (@BranchId = 0 OR BranchID = @BranchId)",
                    (SqlConnection)DataConnection))
                {
                    cmd.Parameters.AddWithValue("@GroupID", groupId);
                    cmd.Parameters.AddWithValue("@BranchId", SessionContext.BranchId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string n = r[0]?.ToString()?.Trim();
                            if (!string.IsNullOrEmpty(n)) set.Add(n);
                        }
                    }
                }
            }
            finally
            {
                if (DataConnection.State == ConnectionState.Open)
                    DataConnection.Close();
            }
            return set;
        }

        private static string GetCell(DataRow row, params string[] candidateColumns)
        {
            foreach (string col in candidateColumns)
            {
                foreach (DataColumn dc in row.Table.Columns)
                {
                    if (string.Equals(dc.ColumnName.Trim(), col, StringComparison.OrdinalIgnoreCase))
                    {
                        return row[dc] == DBNull.Value ? string.Empty : Convert.ToString(row[dc]).Trim();
                    }
                }
            }
            return string.Empty;
        }
    }
}
