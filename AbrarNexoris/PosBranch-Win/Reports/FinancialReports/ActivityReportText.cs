using System;
using System.Collections.Generic;
using System.Globalization;
using System.Data;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace PosBranch_Win.Reports.FinancialReports
{
    internal static class ActivityReportText
    {
        // Labels shared by current records and recorded changes. Fields are in display order.
        private static readonly Field[] Fields =
        {
            new Field("Item", "itemname"), new Field("Description", "description"), new Field("Name", "name", "ledgername", "categoryname",
                "subcategoryname", "brandname", "groupname", "unitname", "branchname", "companyname", "currencyname",
                "reasonname", "offername", "settingkey"),
            new Field("Party type", "partytype"), new Field("Ledger alias", "alias"),
            new Field("Opening debit", "opndebit"), new Field("Opening credit", "opncredit"),
            new Field("Bank details enabled", "providebankdetails"), new Field("GST applicable", "gstapplicable"),
            new Field("VAT applicable", "vatapplicable"), new Field("Affects inventory value", "inventoryvaluesaffected"),
            new Field("Price level enabled", "pricelevelapplicable"), new Field("Ledger currency", "currencyofledger"),
            new Field("Shipping address matches billing", "saddresssamebaddress"),
            new Field("Shipping address 1", "saddress1"), new Field("Shipping address 2", "saddress2"),
            new Field("Shipping address 3", "saddress3"), new Field("Shipping phone", "sphone"),
            new Field("Shipping mobile", "smobile"), new Field("Shipping email", "semail"),
            new Field("Shipping postcode", "szipcode"), new Field("Shipping contact", "scontactperson"),
            new Field("Supplier", "vendorname"), new Field("Customer", "customername", "partyname"),
            new Field("Invoice", "invoiceno"), new Field("Date", "billdate", "purchasedate", "voucherdate", "orderdate",
                "porderdate", "podate", "stockadjustmentdate", "transferdate", "entrydate", "documentdate", "date"),
            new Field("Status date", "statusdate"),
            new Field("Payment method", "paymodename", "paymode", "mode", "paymenttype"),
            new Field("Barcode", "barcode"), new Field("Alternate barcode", "aliasbarcode"),
            new Field("Unit", "unit"), new Field("Pack size", "packing"),
            new Field("Qty", "qty", "quantity", "loadedqty", "unloadedqty"),
            new Field("Return Qty", "returnqty"), new Field("Returned", "returned"),
            new Field("Free qty", "free"), new Field("Cost", "cost", "unitcost", "rate"),
            new Field("Price", "unitprice", "salesprice", "sellingprice", "sprice"),
            new Field("Retail price", "retailprice"), new Field("Wholesale price", "wholesaleprice"),
            new Field("MRP", "mrp"), new Field("Credit price", "creditprice"), new Field("Card price", "cardprice"),
            new Field("Stock", "stock", "available"), new Field("System stock", "systemstock"),
            new Field("Counted stock", "physicalstock"), new Field("Stock adjustment", "qtydifference"),
            new Field("Discount", "billdiscountamt", "orderdiscountamt", "discountamt", "discountamount", "disamt"),
            new Field("Tax", "taxamt"), new Field("Tax rate", "taxper"), new Field("Tax type", "taxtype"), new Field("Rounding", "roundamount", "roundoff"),
            new Field("Total", "netamount", "grandtotal", "totalamount", "nettotal", "totalprice", "amount", "amt",
                "paymentamount", "receiptamount", "settlementamount", "creditamount", "debitamount", "totalsp"),
            new Field("Bill amount", "billamount"), new Field("Balance", "balanceamount", "balance"),
            new Field("Debit", "debit"), new Field("Credit", "credit"),
            new Field("Credit limit", "creditlimit"), new Field("Credit days", "creditperiod", "creditdays"),
            new Field("Username", "username"), new Field("Access level ID", "userlevelid"),
            new Field("Role", "rolename"), new Field("Form", "formkey", "formname"),
            new Field("Can view", "canview"), new Field("Can add", "canadd", "isadd"),
            new Field("Can edit", "canedit", "isedit"), new Field("Can delete", "candelete"),
            new Field("Ledger group ID", "groupid"), new Field("Bill-wise tracking", "maintainbillwisedetails"),
            new Field("Status", "statusname", "status", "itemstatus", "orderstatus", "officesupplystatus"),
            new Field("Active", "isactive", "active"), new Field("Cancelled", "cancelflag"),
            new Field("Deleted", "isdelete", "isdeleted"), new Field("Sales blocked", "blocksale"),
            new Field("Purchases blocked", "blockpurchase"),
            new Field("Reason", "statusreason", "reason"), new Field("Reference", "reference"), new Field("Notes", "notes"), new Field("Narration", "narration"), new Field("Comments", "comments"), new Field("Remarks", "remarks")
        };
        private static readonly Regex FieldWords = new Regex(
            @"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|_", RegexOptions.Compiled);
        private static readonly HashSet<string> BooleanFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "providebankdetails", "gstapplicable", "vatapplicable", "inventoryvaluesaffected", "maintainbillwisedetails",
            "pricelevelapplicable", "isecommerceoperator", "partyasdeemedexporter", "calculateinteresttransactionbytransaction",
            "includetransactiondateforinterestcalculations", "foramountsadded", "foramountdeducted", "saddresssamebaddress",
            "showlastsoldrate"
        };
        private static readonly Regex DatabaseFields = new Regex(
            @"(?:^|[|\r\n])\s*([A-Za-z][A-Za-z0-9_ ]*)\s*[:=]\s*(.*?)(?=\s*(?:[|\r\n]\s*[A-Za-z][A-Za-z0-9_ ]*\s*[:=]|$))",
            RegexOptions.Compiled | RegexOptions.Singleline);
        private static readonly Regex ScreenFields = new Regex(
            @"\b(txtInvoiceNo|txtBilledBy|DtpInoviceDate|dtpPurchaseDate|txtCustomer|txtDisc|textBoxround|textBoxhold|cmpPrice|cmbPaymt|TaxAmt|NetAmt|Paymode|SlNo)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Dictionary<string, string> ScreenLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["txtInvoiceNo"] = "Invoice", ["txtBilledBy"] = "Billed by", ["DtpInoviceDate"] = "Invoice date",
            ["dtpPurchaseDate"] = "Purchase date", ["txtCustomer"] = "Customer", ["txtDisc"] = "Discount",
            ["textBoxround"] = "Rounding", ["textBoxhold"] = "Hold reference", ["cmpPrice"] = "Price level",
            ["cmbPaymt"] = "Payment method", ["TaxAmt"] = "Tax", ["NetAmt"] = "Total",
            ["Paymode"] = "Payment method", ["SlNo"] = "Line"
        };

        internal static string ActionLabel(string value)
        {
            switch (value.ToUpperInvariant())
            {
                case "SAVE": return "Saved";
                case "UPDATE": return "Updated";
                case "DELETE":
                case "DELETED": return "Deleted";
                case "CANCEL":
                case "CANCELLED": return "Cancelled";
                case "HOLD": return "Held";
                case "REACTIVATE": return "Reactivated";
                case "ON FILE": return "On file";
                default: return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(value.ToLower(CultureInfo.CurrentCulture));
            }
        }

        internal static string ReadLog(string text)
        {
            var lines = ScreenFields.Replace(text.Replace(" (txt_unitcost)", ""), match => ScreenLabels[match.Value])
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Select(line => line.Trim(' ', '|'))
                .Where(line => line.Length > 0 && !line.Equals("Header:", StringComparison.OrdinalIgnoreCase) &&
                    !line.Equals("Details:", StringComparison.OrdinalIgnoreCase));
            return string.Join(Environment.NewLine, lines);
        }

        internal static string Summary(string action, string module, string details, object amount)
        {
            string description = ActionLabel(action);
            if (amount != DBNull.Value)
                return $"{description} · Total {amount:N2}";

            var fields = Parse(details);
            if (module == "Item Master" || module == "Ledger Master" || module == "User Account")
            {
                string name = Find(fields, "itemname", "ledgername", "username", "description");
                if (!string.IsNullOrEmpty(name))
                    return description + " · " + name;
            }
            if (fields.Count == 0 && !string.IsNullOrWhiteSpace(details))
            {
                string firstLine = ReadLog(details).Split('\n')[0].TrimEnd('\r');
                if (firstLine.Length > 0)
                    return firstLine.Length <= 110 ? firstLine : firstLine.Substring(0, 107) + "…";
            }
            return description;
        }

        internal static Detail SavedItemDetails(string notes, IEnumerable<DataRow> images, string document)
        {
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in ReadLog(notes).Split('\n'))
            {
                string entry = line.Trim().TrimStart('-').TrimStart();
                int separator = entry.IndexOf(':');
                if (separator > 0)
                    fields[entry.Substring(0, separator)] = entry.Substring(separator + 1).Trim();
            }

            // Older saves recorded the tax rate on the unit rather than in the item notes.
            var taxes = images.Where(row => Convert.ToString(row["Module"]) == "Item Price and Stock" &&
                                            Convert.ToString(row["RowVersion"]) == "After")
                .Select(row => Parse(Convert.ToString(row["Details"]))).ToList();
            string rates = string.Join(", ", taxes.Select(tax => Find(tax, "taxper")).Where(rate => rate.Length > 0)
                .Select(rate => DisplayValue("Tax rate", rate) + "%").Distinct());
            string types = string.Join(", ", taxes.Select(tax => Find(tax, "taxtype")).Where(type => type.Length > 0).Distinct());
            if (!fields.ContainsKey("Tax rate") && rates.Length > 0)
                fields["Tax rate"] = rates;
            if (!fields.ContainsKey("Tax type") && types.Length > 0)
                fields["Tax type"] = types;

            string hsn = images.Where(row => Convert.ToString(row["Module"]) == "Item Master" &&
                                             Convert.ToString(row["RowVersion"]) == "After")
                .Select(row => Find(Parse(Convert.ToString(row["Details"])), "hsncode")).LastOrDefault(value => value.Length > 0);
            if (!fields.ContainsKey("HSN") && !string.IsNullOrEmpty(hsn))
                fields["HSN"] = hsn;

            string description = string.Join(" · ", new[] { "Category", "Brand", "HSN", "Tax type", "Tax rate", "Group" }
                .Where(label => fields.ContainsKey(label) && fields[label].Length > 0)
                .Select(label => $"{label}: {fields[label]}"));
            return description.Length == 0 ? null : new Detail("Item details", null, document, description);
        }

        internal static string ItemClassificationChanges(string notes)
        {
            return string.Join(" · ", ReadLog(notes).Split('\n').Select(line => line.Trim().TrimStart('-').TrimStart())
                .Where(line => Regex.IsMatch(line, @"^(Category|Group|Brand|HSN) changed from ", RegexOptions.IgnoreCase))
                .Select(line => line.Replace(" changed from ", " ").Replace("' to '", "' → '").Replace(" to ", " → ")));
        }

        internal static IEnumerable<Detail> CapturedChanges(IEnumerable<DataRow> rows)
        {
            var seen = new HashSet<Tuple<string, string, long?, string>>();
            var records = rows.Select(row => new Image(row)).GroupBy(image => Tuple.Create(
                image.Module, image.Document, image.Identity, image.Transaction));
            foreach (var record in records)
            {
                var statements = record.GroupBy(image => image.Statement)
                    .OrderBy(statement => statement.Min(image => image.Date)).ToList();

                var first = statements[0].ToList();
                var last = statements[statements.Count - 1].ToList();
                var original = first.Where(image => image.Version == "Before").ToList();
                var final = last.Where(image => image.Version == "After").ToList();

                // An edit can replace a unit or line by deleting and reinserting it.
                // Compare the endpoints when the business key identifies exactly one record.
                if (original.Count == 1 && final.Count == 1)
                {
                    Detail detail = final[0].ChangedDetail(original[0]);
                    if (detail != null && seen.Add(detail.Key))
                        yield return detail;
                    continue;
                }

                if (statements.Count > 1 && first.All(image => image.Action == "SAVE") && final.Count == 1)
                {
                    Detail detail = final[0].Detail(Describe(final[0].Values, separator: final[0].FieldSeparator), "Saved");
                    if (detail != null && seen.Add(detail.Key))
                        yield return detail;
                    continue;
                }

                foreach (var statement in statements)
                {
                    foreach (Detail detail in DescribeStatement(statement))
                        if (seen.Add(detail.Key))
                            yield return detail;
                }
            }
        }

        private static IEnumerable<Detail> DescribeStatement(IEnumerable<Image> statement)
        {
            var images = statement.ToList();
            foreach (var item in images.GroupBy(image => image.Identity))
            {
                var before = item.Where(image => image.Version == "Before").ToList();
                var after = item.Where(image => image.Version == "After").ToList();
                if (images[0].Action == "UPDATE")
                {
                    // Pair unchanged images first to collapse repeated database writes.
                    for (int i = before.Count - 1; i >= 0; i--)
                    {
                        int index = after.FindIndex(image => image.Text == before[i].Text);
                        if (index < 0)
                            continue;
                        before.RemoveAt(i);
                        after.RemoveAt(index);
                    }
                    if (before.Count == 1 && after.Count == 1)
                    {
                        Image updated = after[0];
                        Detail detail = updated.ChangedDetail(before[0]);
                        if (detail != null)
                            yield return detail;
                        continue;
                    }
                }

                foreach (Image image in before.Concat(after))
                {
                    string section = image.Action == "UPDATE"
                        ? image.Version == "Before" ? "Previous values" : "Updated values"
                        : image.Module == "Item Status Rule" ? "Item status"
                        : image.Module.EndsWith(" Posting", StringComparison.Ordinal) || image.Module == "General Payment" ||
                          image.Module == "General Receipt" ? "Ledger posting" : ActionLabel(image.Action);
                    string description = image.Module == "Purchase Return Detail"
                        ? DescribeReturnLine(image.Values) : Describe(image.Values, separator: image.FieldSeparator);
                    Detail detail = image.Detail(description, section);
                    if (detail != null)
                        yield return detail;
                }
            }
        }

        internal static string ReturnGridSnapshot(string notes)
        {
            const string marker = "\nReturn grid:";
            int start = notes.IndexOf(marker, StringComparison.Ordinal);
            return start < 0 ? string.Empty : notes.Substring(start + marker.Length).Trim();
        }

        internal static Detail CurrentDetail(DataRow row, bool purchaseReturn = false)
        {
            string section = Convert.ToString(row["Section"]);
            string record = Convert.ToString(row["Record"]);
            string text = Convert.ToString(row["Details"]);
            var fields = Parse(text);
            string readable = purchaseReturn && section == "Current lines"
                ? DescribeReturnLine(fields) : Describe(fields, record);
            if (readable.Length == 0 && fields.Count == 0)
                readable = ReadLog(text);
            return readable.Length == 0 ? null : new Detail(section, row.Field<long?>("Line"), record, readable,
                SummarizeValues(fields, section, record));
        }

        private static string DescribeReturnLine(Dictionary<string, string> fields)
        {
            var columns = new[]
            {
                new Field("Barcode", "barcode"), new Field("Unit", "unit"), new Field("Packing", "packing"),
                new Field("Cost", "cost"), new Field("Qty", "qty"), new Field("Return Qty", "returnqty"),
                new Field("Reason", "reason"), new Field("Returned", "returned"),
                new Field("Amount", "amount", "totalsp"), new Field("Tax Type", "taxtype"),
                new Field("Tax %", "taxper"), new Field("Tax Amount", "taxamt")
            };
            var parts = new List<string>();
            foreach (Field column in columns)
            {
                string value = Find(fields, column.Keys);
                if (value.Length == 0)
                    continue;
                if (column.Label == "Tax Type")
                    value = value == "I" ? "Incl" : value == "E" ? "Excl" : value;
                parts.Add($"{column.Label}: {DisplayValue(column.Label, value)}");
            }
            return string.Join(" · ", parts);
        }

        private static Dictionary<string, string> Parse(string text)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool encoded = text.StartsWith("SnapshotEncoding=1", StringComparison.Ordinal);
            foreach (Match match in DatabaseFields.Matches(text))
            {
                string key = match.Groups[1].Value.Replace(" ", "");
                if (key.Equals("SnapshotEncoding", StringComparison.OrdinalIgnoreCase))
                    continue;

                string value = match.Groups[2].Value.Trim();
                result[key] = value == "(null)" ? string.Empty
                    : encoded ? WebUtility.UrlDecode(value.Replace("+", "%2B")) : value;
            }
            return result;
        }

        private static string Describe(Dictionary<string, string> values, string record = null, string separator = " · ")
        {
            var parts = new List<string>();
            foreach (var entry in DisplayFields(values.Keys))
            {
                string value = values[entry.Key];
                if (record != null && value.Equals(record, StringComparison.CurrentCultureIgnoreCase) &&
                    (entry.Label == "Item" || entry.Label == "Name" || entry.Label == "Supplier" || entry.Label == "Customer"))
                    continue;

                parts.Add(entry.Label + ": " + DisplayValue(entry.Label, value, entry.Key));
            }
            return string.Join(separator, parts);
        }

        private static IEnumerable<(string Key, string Text)> ChangedFields(Dictionary<string, string> before,
            Dictionary<string, string> after)
        {
            foreach (var entry in DisplayFields(before.Keys.Concat(after.Keys)))
            {
                string oldValue = Find(before, entry.Key);
                string newValue = Find(after, entry.Key);
                if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
                    yield return (entry.Key,
                        FieldChangeText(entry.Label, oldValue, newValue, entry.Key));
            }
            if (Find(after, "credentialschanged") == "1" && Find(before, "credentialschanged") != "1")
                yield return ("CredentialsChanged", "Password changed");
        }

        private static string FieldChangeText(string label, string before, string after, string key) =>
            $"{label} {DisplayValue(label, before, key)} → {DisplayValue(label, after, key)}";

        private static string SummarizeValues(Dictionary<string, string> values, string section, string record)
        {
            var selected = new List<string>();
            void Add(string label, params string[] keys)
            {
                string value = Find(values, keys);
                if (value.Length > 0 && !value.Equals(record, StringComparison.CurrentCultureIgnoreCase))
                    selected.Add(label + " " + DisplayValue(label, value, keys[0]));
            }

            if (section == "Item line" || section == "Current lines" || values.ContainsKey("returnqty"))
            {
                Add("Qty", "qty", "quantity");
                Add("Return qty", "returnqty");
                Add("Returned", "returned");
                Add("Unit", "unit");
                Add("Cost", "cost", "unitcost");
                Add("Price", "unitprice", "salesprice");
                Add("Amount", "totalamount", "totalsp", "amount", "netamount");
                Add("Reason", "reason");
            }
            else if (section.IndexOf("posting", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Add("Debit", "debit");
                Add("Credit", "credit");
                Add("Method", "paymodename", "mode");
            }
            else
            {
                Add("Customer", "customername");
                Add("Supplier", "vendorname");
                Add("Invoice", "invoiceno");
                Add("Method", "paymodename", "paymode", "mode");
                Add("Total", "grandtotal", "netamount", "totalamount", "paymentamount", "receiptamount", "amount");
                Add("Alias", "alias");
                Add("Group", "groupname", "groupid");
                Add("Barcode", "barcode");
                Add("Status", "statusname", "status");
                Add("Access level", "userlevelid");
                Add("Cost", "cost", "unitcost");
                Add("Retail price", "retailprice");
            }
            if (selected.Count == 0)
                selected.AddRange(DisplayFields(values.Keys)
                    .Where(entry => IsSummaryField(entry.Key) && values[entry.Key].Length > 0 &&
                        !values[entry.Key].Equals(record, StringComparison.CurrentCultureIgnoreCase))
                    .Take(3).Select(entry => entry.Label + " " + DisplayValue(entry.Label, values[entry.Key], entry.Key)));

            return ShortDetailText(string.Join(" · ", selected));
        }

        private static bool IsSummaryField(string key) =>
            !key.EndsWith("id", StringComparison.OrdinalIgnoreCase) &&
            !key.Equals("SlNo", StringComparison.OrdinalIgnoreCase) &&
            !key.Equals("BranchName", StringComparison.OrdinalIgnoreCase) &&
            !key.Equals("StockValue", StringComparison.OrdinalIgnoreCase);

        internal static string ShortDetailText(string text)
        {
            string summary = string.Join(" · ", text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim()).Where(line => line.Length > 0).Take(3));
            return summary.Length > 300 ? summary.Substring(0, 297).TrimEnd() + "…" : summary;
        }

        private static IEnumerable<(string Key, string Label)> DisplayFields(IEnumerable<string> keys)
        {
            var remaining = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string key in keys)
                if (!key.Equals("CredentialsChanged", StringComparison.OrdinalIgnoreCase))
                    remaining[key] = key;

            foreach (Field field in Fields)
            {
                string[] matches = field.Keys.Where(remaining.ContainsKey).ToArray();
                foreach (string match in matches)
                {
                    string key = remaining[match];
                    remaining.Remove(match);
                    yield return (key, matches.Length == 1 ? field.Label : ReadableFieldName(key));
                }
            }

            foreach (string key in remaining.Values.OrderBy(key => key, StringComparer.OrdinalIgnoreCase))
                yield return (key, ReadableFieldName(key));
        }

        private static string ReadableFieldName(string key) => FieldWords.Replace(key, " ");

        private static string DisplayValue(string label, string value, string key = null)
        {
            if (string.IsNullOrEmpty(value))
                return "Blank";
            if (BooleanFields.Contains(key ?? "") || label == "Active" || label == "Cancelled" || label == "Deleted" ||
                label.StartsWith("Can ", StringComparison.Ordinal) || label.EndsWith(" blocked", StringComparison.Ordinal))
            {
                if (value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase))
                    return "Yes";
                if (value == "0" || value.Equals("false", StringComparison.OrdinalIgnoreCase))
                    return "No";
            }
            if (label.EndsWith("date", StringComparison.OrdinalIgnoreCase) && DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                return date.TimeOfDay == TimeSpan.Zero ? date.ToString("dd MMM yyyy") : date.ToString("dd MMM yyyy HH:mm:ss.fff");
            if (value.IndexOf('e') >= 0 && decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal amount))
                return amount.ToString("#,##0.############################", CultureInfo.CurrentCulture);
            return value;
        }

        private static string Find(Dictionary<string, string> values, params string[] keys)
        {
            foreach (string key in keys)
                if (values.TryGetValue(key, out string value))
                    return value;
            return "";
        }

        private sealed class Field
        {
            internal readonly string Label;
            internal readonly string[] Keys;

            internal Field(string label, params string[] keys)
            {
                Label = label;
                Keys = keys;
            }
        }

        private sealed class Image
        {
            internal readonly string Module;
            internal readonly string Document;
            internal readonly string Action;
            internal readonly string Version;
            internal readonly string Text;
            internal readonly string Statement;
            internal readonly DateTime Date;
            internal readonly string Transaction;
            internal readonly Dictionary<string, string> Values;

            internal Image(DataRow row)
            {
                Module = Convert.ToString(row["Module"]);
                Document = Convert.ToString(row["DocumentNo"]);
                Action = Convert.ToString(row["ActionType"]);
                Version = Convert.ToString(row["RowVersion"]);
                Text = Convert.ToString(row["Details"]);
                Date = (DateTime)row["ActivityDate"];
                Statement = row["WriteStatementId"] is Guid id
                    ? id.ToString() : Date.ToString("O", CultureInfo.InvariantCulture);
                Transaction = row["WriteTransactionId"] is long transaction
                    ? transaction.ToString(CultureInfo.InvariantCulture) : string.Empty;
                Values = Parse(Text);
            }

            internal string FieldSeparator =>
                Module == "Ledger Master" || Module == "Ledger Terms" || Module == "Ledger Contact Detail" ||
                Module == "Ledger Card Detail" ? Environment.NewLine : " · ";

            internal string Identity => string.Join("|", new[] { Find(Values, "slno"), Find(Values, "unitid"),
                Find(Values, "packing"), Find(Values, "batchid", "batchno") });

            internal Detail ChangedDetail(Image before)
            {
                var changes = ChangedFields(before.Values, Values).ToList();
                var important = changes.Where(change => IsSummaryField(change.Key)).ToList();
                if (important.Count == 0)
                    important = changes;
                string summary = string.Join(" · ", important.Take(5).Select(change => change.Text));
                if (changes.Count > Math.Min(important.Count, 5))
                    summary += $" · +{changes.Count - Math.Min(important.Count, 5)} more";
                return Detail(string.Join(FieldSeparator, changes.Select(change => change.Text)),
                    summary: ShortDetailText(summary));
            }

            internal Detail Detail(string description, string section = "Changed", string summary = null)
            {
                if (string.IsNullOrEmpty(description))
                    return null;
                if (Module == "Item Status Rule")
                    section = "Item status";
                else if (section == "Saved" && Module.EndsWith(" Detail", StringComparison.Ordinal))
                    section = "Item line";
                string record = Find(Values, "itemname", "ledgername", "username", "description");
                if (string.IsNullOrEmpty(record))
                    record = (Module == "Item Status Rule" ? "Item" : Module) + " " + Document;
                long? line = long.TryParse(Find(Values, "slno"), out long number) ? number : (long?)null;
                if (section == "Item line" && line.HasValue && record == Module + " " + Document)
                    record = "Line " + line.Value.ToString(CultureInfo.CurrentCulture);
                if (summary == null)
                    summary = SummarizeValues(Values, section, record);
                return new Detail(section, line, record.Trim(), description, summary);
            }
        }

        internal sealed class Detail
        {
            internal readonly string Section;
            internal readonly long? Line;
            internal readonly string Record;
            internal readonly string Text;
            internal readonly string Summary;
            internal Tuple<string, string, long?, string> Key => Tuple.Create(Section, Record, Line, Text);

            internal Detail(string section, long? line, string record, string text, string summary = null)
            {
                Section = section;
                Line = line;
                Record = record;
                Text = text;
                Summary = !string.IsNullOrWhiteSpace(summary) ? summary : ShortDetailText(text);
            }
        }
    }
}
