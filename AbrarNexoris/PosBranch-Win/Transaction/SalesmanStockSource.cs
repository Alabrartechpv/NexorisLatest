using Infragistics.Win;
using Infragistics.Win.UltraWinGrid;
using ModelClass;
using Repository.MasterRepositry;
using System;
using System.Data;
using System.Windows.Forms;

namespace PosBranch_Win.Transaction
{
    internal static class SalesmanStockSource
    {
        internal const string Column = "StockSalesmanId";

        internal static void Attach(UltraGrid grid, bool automatic = false)
        {
            grid.InitializeLayout += (sender, args) =>
            {
                if (args.Layout.Bands.Count == 0) return;
                using (var repository = new SalesmanRepository())
                {
                    DataTable salesmen = repository.GetSalesmen();
                    if (salesmen.Columns.Count == 0 || salesmen.Rows.Count == 0)
                    {
                        if (args.Layout.Bands[0].Columns.Exists(Column))
                            args.Layout.Bands[0].Columns[Column].Hidden = true;
                        return;
                    }
                    var band = args.Layout.Bands[0];
                    if (!band.Columns.Exists(Column))
                        band.Columns.Add(Column);
                    var column = band.Columns[Column];
                    column.Header.Caption = automatic ? "Assigned Salesman / Stock Source" : "Stock Source";
                    column.Hidden = false;
                    column.Width = 145;
                    var list = new ValueList();
                    list.ValueListItems.Add(0, "General Stock");
                    foreach (DataRow salesman in salesmen.Rows)
                        list.ValueListItems.Add(Convert.ToInt32(salesman["SalesmanId"]), Convert.ToString(salesman["SalesmanName"]));
                    column.ValueList = list;
                    column.Style = Infragistics.Win.UltraWinGrid.ColumnStyle.DropDownList;
                    column.CellActivation = automatic ? Activation.NoEdit : Activation.AllowEdit;
                }
            };
        }

        internal static void Copy(UltraGrid source, DataGridView target)
        {
            if (source.DisplayLayout.Bands.Count == 0 || !source.DisplayLayout.Bands[0].Columns.Exists(Column))
                return;
            if (!target.Columns.Contains(Column))
                target.Columns.Add(Column, Column);
            foreach (DataGridViewRow row in target.Rows)
            {
                if (row.IsNewRow) continue;
                string key = target.Columns.Contains("SlNO") ? "SlNO" : target.Columns.Contains("No") ? "No" : null;
                if (key == null) continue;
                string line = Convert.ToString(row.Cells[key].Value);
                foreach (UltraGridRow original in source.Rows)
                {
                    if (!original.Cells.Exists(key) || Convert.ToString(original.Cells[key].Value) != line)
                        continue;
                    object owner = original.Cells[Column].Value;
                    if (owner != DBNull.Value && owner != null)
                        row.Cells[Column].Value = owner;
                    break;
                }
            }
        }

        internal static void Restore(UltraGrid grid, string kind, long document)
        {
            if (grid.DisplayLayout.Bands.Count == 0 || !grid.DisplayLayout.Bands[0].Columns.Exists(Column))
                return;
            using (var repository = new SalesmanRepository())
            {
                var sources = repository.GetSources(kind, document);
                foreach (UltraGridRow row in grid.Rows)
                {
                    string key = row.Cells.Exists("SlNO") ? "SlNO" : row.Cells.Exists("No") ? "No" : null;
                    if (key != null && int.TryParse(Convert.ToString(row.Cells[key].Value), out int line) && sources.TryGetValue(line, out int owner))
                        row.Cells[Column].Value = owner;
                }
            }
        }
    }
}
