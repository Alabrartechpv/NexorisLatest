using ModelClass.TransactionModels;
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

        internal static string ItemNameAtUpdate(string notes, bool itemActivityLog, IEnumerable<DataRow> captured)
        {
            if (itemActivityLog)
            {
                int end = notes.IndexOfAny(new[] { '|', '\r', '\n' });
                string name = (end < 0 ? notes : notes.Substring(0, end)).Trim();
                if (name.Length > 0)
                    return name;
            }

            string capturedName = captured.Where(row => Convert.ToString(row["Module"]) == "Item Master" &&
                    Convert.ToString(row["RowVersion"]) == "After")
                .Select(row => Find(Parse(Convert.ToString(row["Details"])), "itemname", "description"))
                .LastOrDefault(name => name.Length > 0);
            return capturedName ?? Find(Parse(notes), "itemname", "description");
        }

        internal static string ItemClassificationChanges(string notes)
        {
            return string.Join(" · ", ReadLog(notes).Split('\n').Select(line => line.Trim().TrimStart('-').TrimStart())
                .Where(line => Regex.IsMatch(line, @"^(Category|Group|Brand|HSN) changed from ", RegexOptions.IgnoreCase))
                .Select(line => line.Replace(" changed from ", " ").Replace("' to '", "' → '").Replace(" to ", " → ")));
        }

        private static readonly Regex LoggedUnitChange = new Regex(
            @"^(?:Added new Unit|Removed / Deleted Unit) '(?<unit>.+?)'(?:: (?<values>.*))?$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        internal static IEnumerable<Detail> ItemUnitChanges(string notes)
        {
            foreach (string line in ReadLog(notes).Split('\n'))
            {
                Match match = LoggedUnitChange.Match(line.Trim().TrimStart('-').TrimStart());
                if (!match.Success)
                    continue;

                string unit = match.Groups["unit"].Value;
                string values = match.Groups["values"].Value.Replace(" = ", " ").Replace(", ", " · ");
                yield return UnitChange(unit, match.Value.StartsWith("Added", StringComparison.OrdinalIgnoreCase), values);
            }
        }

        private static Detail UnitChange(string unit, bool added, string values)
        {
            string text = (added ? "Added unit " : "Removed unit ") + unit;
            if (!string.IsNullOrWhiteSpace(values))
                text += " · " + values;
            return new Detail("Unit change", null, unit, text, unitAdded: added);
        }

        private static readonly HashSet<string> CalculatedFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "subtotal", "grandtotal", "nettotal", "netamount", "totalamount", "totalsp", "amount",
            "baseamount", "basecost", "gross", "taxamt", "taxamount", "cessamt", "kfcessamt",
            "balance", "balanceamount", "receivedamount", "tenderedamount", "marginper", "marginamt",
            "stock", "stockvalue", "oldqty", "unitsp", "discountamt", "voucherid", "createddate",
            "modifieddate", "updatedon", "transactiondate", "userid", "username", "counterid"
        };

        private static readonly Regex LoggedEdit = new Regex(
            @"^(?<label>.+?)\s+(?:updated|changed) from\s+(?<before>.+?)\s+to\s+(?<after>.+)$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        internal static IEnumerable<Detail> FormEdits(string notes, string document)
        {
            foreach (string line in ReadLog(notes).Split('\n'))
            {
                string text = line.Trim().TrimStart('-').TrimStart();
                if (text.StartsWith("Added item ", StringComparison.OrdinalIgnoreCase) ||
                    text.StartsWith("Removed item ", StringComparison.OrdinalIgnoreCase) ||
                    text.StartsWith("new item ", StringComparison.OrdinalIgnoreCase))
                {
                    int firstQuote = text.IndexOf('"');
                    int lastQuote = text.LastIndexOf('"');
                    if (firstQuote >= 0 && lastQuote > firstQuote)
                    {
                        string verb = text.StartsWith("Removed", StringComparison.OrdinalIgnoreCase) ? "Removed" : "Added";
                        yield return new Detail("Changed", null, document,
                            $"{verb} item {text.Substring(firstQuote + 1, lastQuote - firstQuote - 1)}");
                    }
                    continue;
                }

                var changes = new List<string>();
                foreach (string part in text.Split(new[] { "; " }, StringSplitOptions.None))
                {
                    Match match = LoggedEdit.Match(part);
                    if (!match.Success)
                        continue;

                    string label = match.Groups["label"].Value;
                    string field = label.Substring(label.LastIndexOf(':') + 1).Trim();
                    string normalized = Regex.Replace(field, @"[^A-Za-z0-9]", "");
                    if (CalculatedFields.Contains(normalized) || normalized.Equals("Tax", StringComparison.OrdinalIgnoreCase) ||
                        normalized.Equals("Total", StringComparison.OrdinalIgnoreCase) ||
                        normalized.Equals("SPrice", StringComparison.OrdinalIgnoreCase))
                        continue;
                    string before = match.Groups["before"].Value;
                    string after = match.Groups["after"].Value;
                    if (IsRoundingField(normalized) && SameRoundingValue(before, after))
                        continue;

                    changes.Add($"{label} {before} → {after}");
                }

                if (changes.Count > 0)
                    yield return new Detail("Changed", null, document, string.Join(" · ", changes));
            }
        }

        private static bool IsRoundingField(string field) =>
            field.Equals("rounding", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("roundoff", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("roundamount", StringComparison.OrdinalIgnoreCase);

        private static bool SameRoundingValue(string before, string after)
        {
            bool ParseNumber(string text, out decimal value)
            {
                text = text.Trim().Trim('"');
                return decimal.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) ||
                    decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            }

            return ParseNumber(before, out decimal oldValue) && ParseNumber(after, out decimal newValue) &&
                oldValue == newValue;
        }

        internal static bool IsInvoice(string module) => module == "Sales Invoice" || module == "Purchase Invoice";

        internal static string SalesInvoiceUpdate(string notes, IEnumerable<DataRow> captured, object amount, string changes)
        {
            var images = captured.Select(row => new Image(row)).Where(image => image.Version == "After").ToList();
            var header = images.OrderBy(image => image.Date).LastOrDefault(image => image.Module == "Sales Invoice");
            string customer = header == null ? string.Empty : Find(header.Values, "customername", "partyname");

            // The activity log prefix contains the invoice number, customer, and payment method.
            if (customer.Length == 0)
            {
                var prefix = notes.Split(new[] { '\r', '\n' }, 2)[0].Split(new[] { " | " }, 4, StringSplitOptions.None);
                if (prefix.Length == 4)
                    customer = prefix[1].Trim();
            }

            var items = new List<string>();
            bool readingItems = false;
            foreach (string line in notes.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string text = line.Trim();
                if (text.Equals("Items:", StringComparison.OrdinalIgnoreCase))
                    readingItems = true;
                else if (text.Equals("Changes:", StringComparison.OrdinalIgnoreCase))
                    break;
                else if (readingItems && text.Length >= 4 && text.StartsWith("- \"", StringComparison.Ordinal) && text.EndsWith("\"", StringComparison.Ordinal))
                    items.Add(text.Substring(3, text.Length - 4));
            }
            if (items.Count == 0)
            {
                items.AddRange(images.Where(image => image.Module == "Sales Invoice Detail")
                    .GroupBy(image => Find(image.Values, "slno", "itemid"))
                    .Select(line => line.OrderBy(image => image.Date).Last())
                    .Select(image => Find(image.Values, "itemname", "description")));
            }

            var context = new List<string>();
            if (customer.Length > 0)
                context.Add("Customer " + customer);
            if (amount != DBNull.Value)
                context.Add($"Total amount {amount:N2}");
            string itemNames = string.Join(", ", items.Where(item => !string.IsNullOrWhiteSpace(item))
                .Distinct(StringComparer.OrdinalIgnoreCase));
            if (itemNames.Length > 0)
                context.Add("Items " + itemNames);

            if (context.Count == 0)
                return changes;
            string summary = string.Join(" · ", context);
            return changes.Length > 0 ? summary + Environment.NewLine + changes : summary;
        }

        private static readonly Regex PurchaseSavedLine = new Regex(
            @"^-\s*(?<line>\d+)\.\s*(?<item>.+?), Qty:\s*(?<qty>[^,]+), Cost:\s*(?<cost>[^,]+).*?, NetAmt:\s*(?<amount>[^,]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex SalesSavedLine = new Regex(
            @"^Qty\s+(?<qty>[^,]+),(?: Cost\s+(?<cost>[^,]+),)?.*?TotalAmount\s+(?<amount>[^,]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        internal static string SavedForm(string module, string notes, IEnumerable<DataRow> captured, object amount)
        {
            if (module == "Salesman Stock Assignment" || module == "Salesman Settlement")
                return ReadLog(notes);

            if (IsInvoice(module) || (module == "Sales Return" && captured.Any()))
            {
                var details = module == "Sales Return" ? SavedSalesReturn(captured, amount)
                    : SavedInvoice(module, notes, captured, amount);
                string snapshot = string.Join(Environment.NewLine, details
                    .Select(detail => detail.Line.HasValue ? $"{detail.Record}: {detail.Text}" : detail.Text));
                return snapshot.Length > 0 ? snapshot : Summary("SAVE", module, notes, amount);
            }

            string returnGrid = module == "Purchase Return" ? ReturnGridSnapshot(notes) : string.Empty;
            if (returnGrid.Length > 0)
                return returnGrid;

            if ((module == "Item Master" || module.EndsWith(" Return", StringComparison.Ordinal) ||
                module == "Stock Adjustment") && !notes.StartsWith("SnapshotEncoding=1", StringComparison.Ordinal) &&
                notes.IndexOf('\n') >= 0)
                return ReadLog(notes);

            var fields = Parse(notes);
            if (module == "Journal")
                return SavedJournal(fields, captured);

            if (module == "General Payment" || module == "General Receipt")
            {
                // The cash/bank posting carries the full voucher total on one line.
                string totalField = module == "General Payment" ? "credit" : "debit";
                var postings = captured.Where(row => Convert.ToString(row["Module"]) == module &&
                    Convert.ToString(row["ActionType"]) == "SAVE" && Convert.ToString(row["RowVersion"]) == "After")
                    .Select(row => Parse(Convert.ToString(row["Details"])));
                decimal? total = postings.Concat(new[] { fields })
                    .Select(posting => decimal.TryParse(Find(posting, totalField), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out decimal value) && value > 0 ? (decimal?)value : null)
                    .Max();

                string description = Find(fields, "narration");
                object voucherAmount = total.HasValue ? (object)total.Value : amount;
                string amountLabel = module == "General Receipt" ? "Received" : "Amount";
                string amountText = voucherAmount == null || voucherAmount == DBNull.Value
                    ? string.Empty : $"{amountLabel} {voucherAmount:N2}";
                if (description.Length == 0)
                    return amountText.Length > 0 ? amountText : "Saved";
                return amountText.Length > 0 ? amountText + " · " + description : description;
            }

            string summary = SummarizeValues(fields, "Saved", null);
            if (module == "Shift Closing")
            {
                var denominationAmounts = captured
                    .Where(row => Convert.ToString(row["Module"]) == "Shift Denomination" &&
                        Convert.ToString(row["ActionType"]) == "SAVE" && Convert.ToString(row["RowVersion"]) == "After")
                    .Select(row => Find(Parse(Convert.ToString(row["Details"])), "amount", "totalamount"))
                    .Select(value => decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture,
                        out decimal parsed) ? (decimal?)parsed : null)
                    .ToArray();
                if (denominationAmounts.Length > 0 && denominationAmounts.All(value => value.HasValue))
                {
                    string total = $"Total {denominationAmounts.Sum():N2}";
                    return summary.Length > 0 ? summary + " · " + total : total;
                }
            }

            return summary.Length > 0 ? summary : Summary("SAVE", module, notes, amount);
        }

        private static string SavedJournal(Dictionary<string, string> fields, IEnumerable<DataRow> captured)
        {
            var postings = captured
                .Where(row => Convert.ToString(row["Module"]) == "Journal Posting" &&
                    Convert.ToString(row["ActionType"]) == "SAVE" && Convert.ToString(row["RowVersion"]) == "After")
                .Select(row => Parse(Convert.ToString(row["Details"]))).ToList();
            if (postings.Count == 0)
                postings.Add(fields);

            decimal Total(string key) => postings.Sum(posting => decimal.TryParse(Find(posting, key),
                NumberStyles.Float, CultureInfo.InvariantCulture, out decimal value) ? value : 0m);

            string mainNarration = Find(fields, "journalnarration");
            string narration = mainNarration.StartsWith("#", StringComparison.Ordinal)
                ? mainNarration.Substring(1)
                : Find(postings.OrderBy(posting => int.TryParse(Find(posting, "slno"), out int line)
                    ? line : int.MaxValue).First(), "narration");

            decimal debit = Total("debit");
            decimal credit = Total("credit");
            var parts = new List<string>();
            if (debit != 0 || credit != 0)
            {
                string debitText = debit != 0 ? debit.ToString("N2") : "—";
                string creditText = credit != 0 ? credit.ToString("N2") : "—";
                parts.Add($"Debit {debitText} - Credit {creditText}");
            }
            if (narration.Length > 0)
                parts.Add(narration);
            return parts.Count > 0 ? string.Join(" - ", parts) : "Saved";
        }

        internal static IEnumerable<Detail> SavedInvoice(string module, string notes, IEnumerable<DataRow> captured, object total)
        {
            bool sale = module == "Sales Invoice";
            var images = captured.Select(row => new Image(row)).Where(image => image.Version == "After").ToList();
            var header = images.LastOrDefault(image => image.Module == module)?.Values
                ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string party = Find(header, sale ? "customername" : "vendorname");
            string payment = Find(header, "paymodename", "paymode", "mode");
            var notedLines = new Dictionary<long, (string Item, string Qty, string Cost, string Amount)>();
            string salesItem = null;
            long salesLineNumber = 0;

            foreach (string raw in notes.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string text = raw.Trim();
                string entry = text.TrimStart('-').TrimStart();
                if (party.Length == 0 && entry.StartsWith(sale ? "txtCustomer:" : "Vendor:", StringComparison.OrdinalIgnoreCase))
                    party = entry.Substring(entry.IndexOf(':') + 1).Trim().Trim('"');
                if (payment.Length == 0 && entry.StartsWith("cmbPaymt:", StringComparison.OrdinalIgnoreCase))
                    payment = entry.Substring(entry.IndexOf(':') + 1).Trim().Trim('"');

                Match match = sale ? SalesSavedLine.Match(text) : PurchaseSavedLine.Match(text);
                if (sale && entry.StartsWith("\"") && entry.EndsWith("\"") && entry.Length > 2)
                    salesItem = entry.Trim('"');

                if (!match.Success || (sale && salesItem == null))
                    continue;
                long line = sale ? ++salesLineNumber : long.Parse(match.Groups["line"].Value, CultureInfo.InvariantCulture);
                notedLines[line] = (sale ? salesItem : match.Groups["item"].Value, match.Groups["qty"].Value.Trim(),
                    match.Groups["cost"].Value.Trim(), match.Groups["amount"].Value.Trim());
                salesItem = null;
            }

            if (party.Length == 0 || (sale && payment.Length == 0))
            {
                string[] prefix = notes.Split(new[] { '\r', '\n' }, 2)[0].Split('|');
                if (party.Length == 0 && prefix.Length >= 3)
                    party = prefix[1].Trim();
                if (sale && payment.Length == 0 && prefix.Length >= 4)
                    payment = prefix[2].Trim();
            }

            string amountCaption = sale ? "Amount" : "Net amount";
            var headerFields = new List<string>();
            if (party.Length > 0)
                headerFields.Add((sale ? "Customer " : "Vendor ") + party);
            if (sale && payment.Length > 0)
                headerFields.Add("Payment method " + payment);
            if (total != DBNull.Value)
                headerFields.Add($"{amountCaption} {total:N2}");
            if (headerFields.Count > 0)
                yield return new Detail("Saved", null, module, string.Join(" · ", headerFields));

            var lines = new SortedDictionary<long, (string Item, string Qty, string Cost, string Amount)>(notedLines);
            foreach (Image image in images.Where(image => image.Module == module + " Detail"))
            {
                if (!long.TryParse(Find(image.Values, "slno"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long line))
                    continue;
                lines.TryGetValue(line, out var noted);
                // Match the recorded line by item as well as its number before using form-log values.
                string item = Find(image.Values, "itemname", "description");
                if (item.Length > 0 && !string.Equals(item, noted.Item, StringComparison.OrdinalIgnoreCase))
                    noted = default;
                string qty = Find(image.Values, "qty", "quantity");
                string cost = Find(image.Values, "cost");
                string lineAmount = noted.Amount;
                if (string.IsNullOrEmpty(lineAmount))
                    lineAmount = Find(image.Values, "netamount", "totalamount", "amount");
                if (!sale && string.IsNullOrEmpty(lineAmount) &&
                    decimal.TryParse(qty, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal quantity) &&
                    decimal.TryParse(cost, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal unitCost))
                {
                    decimal.TryParse(Find(image.Values, "taxamt"), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal tax);
                    lineAmount = (quantity * unitCost + tax).ToString(CultureInfo.InvariantCulture);
                }
                lines[line] = (item.Length == 0 ? noted.Item : item, qty.Length == 0 ? noted.Qty : qty,
                    cost.Length == 0 ? noted.Cost : cost, lineAmount);
            }

            foreach (var line in lines)
            {
                var item = line.Value;
                var parts = new List<string>();
                if (!string.IsNullOrEmpty(item.Qty))
                    parts.Add("Qty " + DisplayValue("Qty", item.Qty));
                if (!string.IsNullOrEmpty(item.Cost))
                    parts.Add("Cost " + DisplayValue("Cost", item.Cost));
                if (!string.IsNullOrEmpty(item.Amount))
                    parts.Add(amountCaption + " " + DisplayValue(amountCaption, item.Amount));
                if (parts.Count > 0)
                    yield return new Detail("Item line", line.Key, item.Item ?? "Item", string.Join(" · ", parts));
            }
        }

        private static IEnumerable<Detail> SavedSalesReturn(IEnumerable<DataRow> captured, object total)
        {
            var images = captured.Select(row => new Image(row)).Where(image => image.Version == "After").ToList();
            var header = images.LastOrDefault(image => image.Module == "Sales Return");
            var headerFields = new List<string>();
            if (header != null)
            {
                string customer = Find(header.Values, "customername", "partyname");
                string payment = Find(header.Values, "paymodename", "paymode", "mode");
                if (customer.Length > 0)
                    headerFields.Add("Customer " + customer);
                if (payment.Length > 0)
                    headerFields.Add("Payment method " + payment);
            }
            if (total != DBNull.Value)
                headerFields.Add($"Amount {total:N2}");
            if (headerFields.Count > 0)
                yield return new Detail("Saved", null, "Sales Return", string.Join(" · ", headerFields));

            var lines = new SortedDictionary<long, Dictionary<string, string>>();
            foreach (Image image in images.Where(image => image.Module == "Sales Return Detail"))
            {
                if (long.TryParse(Find(image.Values, "slno"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long line))
                    lines[line] = image.Values;
            }

            foreach (var line in lines)
            {
                string item = Find(line.Value, "itemname", "description");
                string qty = Find(line.Value, "qty", "quantity");
                string amount = Find(line.Value, "amount", "netamount", "totalamount");
                string unitPrice = Find(line.Value, "salesprice", "unitprice", "sprice");
                string returned = Find(line.Value, "returnqty");

                var parts = new List<string>();
                if (qty.Length > 0)
                    parts.Add("Qty " + DisplayValue("Qty", qty));
                if (unitPrice.Length > 0)
                    parts.Add("Unit price " + DisplayValue("Unit price", unitPrice));
                if (amount.Length > 0)
                    parts.Add("Amount " + DisplayValue("Amount", amount));
                if (returned.Length > 0)
                    parts.Add("Returned " + DisplayValue("Returned", returned));
                if (parts.Count > 0)
                    yield return new Detail("Item line", line.Key, item.Length > 0 ? item : $"Line {line.Key}", string.Join(" · ", parts));
            }
        }

        internal static IEnumerable<Detail> CapturedChanges(IEnumerable<DataRow> rows, string editedModule = null, bool documentEdit = false)
        {
            var seen = new HashSet<Tuple<string, string, long?, string>>();
            var records = rows.Select(row => new Image(row))
                .Where(image => !documentEdit || image.Module == editedModule || image.Module == editedModule + " Detail")
                .GroupBy(image => Tuple.Create(image.Module, image.Document,
                    documentEdit ? Find(image.Values, "slno") : image.Identity, image.Transaction));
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
                    Detail detail = final[0].ChangedDetail(original[0], documentEdit);
                    if (detail != null && seen.Add(detail.Key))
                        yield return detail;
                    continue;
                }

                if (editedModule == "Item Master" && record.Key.Item1 == "Item Price and Stock")
                {
                    bool added = original.Count == 0 && final.Count == 1 && first.All(image => image.Action == "SAVE");
                    bool removed = original.Count == 1 && final.Count == 0 && last.All(image => image.Action == "DELETE");
                    if (added || removed)
                    {
                        Image image = added ? final[0] : original[0];
                        string unit = Find(image.Values, "unit");
                        if (!string.IsNullOrWhiteSpace(unit))
                        {
                            Detail detail = UnitChange(unit, added, added ? SummarizeUnit(image.Values) : string.Empty);
                            if (seen.Add(detail.Key))
                                yield return detail;
                            continue;
                        }
                    }
                }

                if (editedModule == null && statements.Count > 1 && first.All(image => image.Action == "SAVE") && final.Count == 1)
                {
                    Detail detail = final[0].Detail(Describe(final[0].Values, separator: final[0].FieldSeparator), "Saved");
                    if (detail != null && seen.Add(detail.Key))
                        yield return detail;
                    continue;
                }

                foreach (var statement in statements)
                {
                    foreach (Detail detail in DescribeStatement(statement, editedModule != null, documentEdit))
                        if (seen.Add(detail.Key))
                            yield return detail;
                }
            }
        }

        private static string SummarizeUnit(Dictionary<string, string> values)
        {
            return string.Join(" · ", DisplayFields(values.Keys)
                .Where(field => new[] { "packing", "cost", "retailprice", "wholesaleprice", "mrp", "taxper" }
                    .Contains(field.Key, StringComparer.OrdinalIgnoreCase) && values[field.Key].Length > 0)
                .Select(field => field.Label + " " + DisplayValue(field.Label, values[field.Key], field.Key)));
        }

        private static IEnumerable<Detail> DescribeStatement(IEnumerable<Image> statement, bool changesOnly, bool documentEdit)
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
                        Detail detail = updated.ChangedDetail(before[0], documentEdit);
                        if (detail != null)
                            yield return detail;
                        continue;
                    }
                }

                foreach (Image image in before.Concat(after))
                {
                    if (changesOnly)
                    {
                        if (documentEdit && image.Module.EndsWith(" Detail", StringComparison.Ordinal) &&
                            (image.Action == "SAVE" || image.Action == "DELETE"))
                            yield return image.Detail(image.Action == "SAVE" ? "Item added" : "Item removed");
                        continue;
                    }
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

        internal static JournalVoucher VoucherSnapshot(DataRow row, IEnumerable<DataRow> images)
        {
            string module = Convert.ToString(row["Module"]);
            bool payment = module == "General Payment";
            if (!payment && module != "General Receipt")
                return null;

            string action = Convert.ToString(row["ActionType"]);
            string version = action == "DELETE" ? "Before" : "After";
            var postings = images.Where(image => Convert.ToString(image["Module"]) == module &&
                    Convert.ToString(image["RowVersion"]) == version &&
                    Convert.ToString(image["ActionType"]) == action)
                .Select(image => Parse(Convert.ToString(image["Details"]))).ToList();
            if (postings.Count == 0 || !long.TryParse(Convert.ToString(row["DocumentNo"]), out long voucherId))
                return null;

            var header = postings[0];
            if (!DateTime.TryParse(Find(header, "VoucherDate"), CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime voucherDate))
                return null;

            var voucher = new JournalVoucher
            {
                VoucherID = voucherId,
                VoucherNumber = Find(header, "VoucherNumber"),
                VoucherDate = voucherDate,
                VoucherType = payment ? "GENPAY" : "GENREC",
                BranchID = row.Field<int?>("EventBranchId") ?? 0,
                FinYearID = row.Field<int?>("EventFinYearId") ?? 0,
                Narration = Find(header, "Narration")
            };
            foreach (var posting in postings)
            {
                if (!long.TryParse(Find(posting, "LedgerID"), out long ledgerId) ||
                    !int.TryParse(Find(posting, "SlNo"), out int lineNo) ||
                    !decimal.TryParse(Find(posting, "Debit"), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal debit) ||
                    !decimal.TryParse(Find(posting, "Credit"), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal credit))
                    return null;

                voucher.Lines.Add(new JournalVoucherLine
                {
                    SlNo = lineNo,
                    LedgerID = ledgerId,
                    LedgerName = Find(posting, "LedgerName"),
                    Debit = debit,
                    Credit = credit,
                    Narration = Find(posting, "Narration")
                });
            }

            if (voucher.Lines.Count < 2 || voucher.TotalDebit <= 0 || voucher.TotalDebit != voucher.TotalCredit)
                return null;
            voucher.Lines = voucher.Lines.OrderBy(line => line.SlNo).ToList();
            return voucher;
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
                if (!string.Equals(oldValue, newValue, StringComparison.Ordinal) &&
                    !(IsRoundingField(entry.Key) && SameRoundingValue(oldValue, newValue)))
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

            internal Detail ChangedDetail(Image before, bool documentEdit)
            {
                var changes = ChangedFields(before.Values, Values)
                    .Where(change => !documentEdit || (!CalculatedFields.Contains(change.Key) && IsSummaryField(change.Key)))
                    .ToList();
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
                if (Module == "Item Price and Stock" && section == "Changed")
                {
                    string unit = Find(Values, "unit");
                    if (unit.Length > 0)
                        record = unit;
                }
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
            internal readonly bool? UnitAdded;
            internal Tuple<string, string, long?, string> Key => Tuple.Create(Section, Record, Line, Text);

            internal Detail(string section, long? line, string record, string text, string summary = null, bool? unitAdded = null)
            {
                Section = section;
                Line = line;
                Record = record;
                Text = text;
                UnitAdded = unitAdded;
                Summary = !string.IsNullOrWhiteSpace(summary) ? summary : ShortDetailText(text);
            }
        }
    }
}
