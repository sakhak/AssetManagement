using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Application.Contracts.Reports;
using ClosedXML.Excel;

namespace AssetManagement.Infrastructure.Reporting;

public sealed class ClosedXmlReportExporter : IReportExporter
{
    private const string MoneyFormat = "#,##0.00";
    private const string IntegerFormat = "#,##0";
    private const string PercentFormat = "0.0%";
    private const string DateFormat = "dd mmm yyyy";
    private static readonly char[] InvalidSheetChars = ['\\', '/', '?', '*', '[', ']', ':'];

    public byte[] ToExcel(ReportDocument document)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Title = document.Title;
        workbook.Properties.Author = document.GeneratedBy;

        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in document.Tables)
        {
            var sheet = workbook.Worksheets.Add(UniqueSheetName(table.Name, usedNames));
            WriteTable(sheet, document, table);
        }

        if (workbook.Worksheets.Count == 0) workbook.Worksheets.Add("Report");

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteTable(IXLWorksheet sheet, ReportDocument document, ReportTable table)
    {
        var row = 1;
        sheet.Cell(row, 1).Value = document.Title;
        sheet.Cell(row, 1).Style.Font.Bold = true;
        sheet.Cell(row, 1).Style.Font.FontSize = 14;
        row++;

        var generated = $"Generated {document.GeneratedAt:dd MMM yyyy HH:mm}";
        if (!string.IsNullOrWhiteSpace(document.GeneratedBy)) generated += $" by {document.GeneratedBy}";
        sheet.Cell(row++, 1).Value = generated;

        foreach (var (name, value) in document.Parameters)
        {
            sheet.Cell(row, 1).Value = name;
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 2).Value = value;
            row++;
        }

        row++;
        var headerRow = row;
        for (var c = 0; c < table.Columns.Count; c++)
        {
            var cell = sheet.Cell(headerRow, c + 1);
            cell.Value = table.Columns[c].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
            cell.Style.Alignment.Horizontal = IsNumeric(table.Columns[c].Kind) ? XLAlignmentHorizontalValues.Right : XLAlignmentHorizontalValues.Left;
        }

        row++;
        foreach (var values in table.Rows) WriteRow(sheet, table, values, row++, bold: false);
        foreach (var values in table.TotalRows) WriteRow(sheet, table, values, row++, bold: true);

        sheet.SheetView.FreezeRows(headerRow);
        if (table.Rows.Count > 0 && table.Columns.Count > 0)
            sheet.Range(headerRow, 1, headerRow + table.Rows.Count, table.Columns.Count).SetAutoFilter();

        sheet.Columns().AdjustToContents(headerRow, row, 8, 60);
    }

    private static void WriteRow(IXLWorksheet sheet, ReportTable table, object?[] values, int row, bool bold)
    {
        for (var c = 0; c < table.Columns.Count && c < values.Length; c++)
        {
            var cell = sheet.Cell(row, c + 1);
            var kind = table.Columns[c].Kind;
            var value = values[c];

            switch (value)
            {
                case null:
                    break;
                case decimal m:
                    cell.Value = m;
                    break;
                case int i:
                    cell.Value = i;
                    break;
                case DateTime dt:
                    cell.Value = dt;
                    break;
                default:
                    cell.Value = value.ToString();
                    break;
            }

            cell.Style.NumberFormat.Format = kind switch
            {
                ReportColumnKind.Money => MoneyFormat,
                ReportColumnKind.Integer => IntegerFormat,
                ReportColumnKind.Percent => PercentFormat,
                ReportColumnKind.Date => DateFormat,
                _ => "@"
            };

            if (kind == ReportColumnKind.Text) cell.Style.NumberFormat.Format = "General";
            if (IsNumeric(kind)) cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            if (bold)
            {
                cell.Style.Font.Bold = true;
                cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            }
        }
    }

    private static bool IsNumeric(ReportColumnKind kind) =>
        kind is ReportColumnKind.Money or ReportColumnKind.Integer or ReportColumnKind.Percent;

    private static string UniqueSheetName(string name, HashSet<string> used)
    {
        var clean = new string((string.IsNullOrWhiteSpace(name) ? "Report" : name).Where(ch => !InvalidSheetChars.Contains(ch)).ToArray());
        if (clean.Length > 31) clean = clean[..31];

        var candidate = clean;
        for (var n = 2; !used.Add(candidate); n++)
        {
            var suffix = $" ({n})";
            candidate = clean[..Math.Min(clean.Length, 31 - suffix.Length)] + suffix;
        }

        return candidate;
    }
}
