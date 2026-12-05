using ClosedXML.Excel;
using Folder2Excel.Models;

namespace Folder2Excel.Services;

public sealed class ExcelExporter
{
    public void Export(
        string outputPath,
        string driveName,
        IEnumerable<FileRecord> files)
    {
        const int maxRowsPerSheet = 1_048_576;

        using var workbook = new XLWorkbook();

        IXLWorksheet worksheet = null!;
        var sheetNumber = 0;
        var row = 0;

        void CreateWorksheet()
        {
            sheetNumber++;

            worksheet = workbook.Worksheets.Add($"Files {sheetNumber}");

            // Header
            worksheet.Cell(1, 1).Value = "File name";
            worksheet.Cell(1, 2).Value = "Relative path";
            worksheet.Cell(1, 3).Value = "Extension";
            worksheet.Cell(1, 4).Value = "Size (bytes)";
            worksheet.Cell(1, 5).Value = "Last modified";

            // Formatting
            var header = worksheet.Range(1, 1, 1, 5);
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.LightBlue;

            worksheet.SheetView.FreezeRows(1);
            worksheet.RangeUsed()?.SetAutoFilter();

            worksheet.Column(1).Width = 35;
            worksheet.Column(2).Width = 55;
            worksheet.Column(3).Width = 15;
            worksheet.Column(4).Width = 18;
            worksheet.Column(5).Width = 22;

            worksheet.Column(5).Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
            worksheet.Column(4).Style.NumberFormat.Format = "#,##0";

            row = 1;
        }

        CreateWorksheet();

        foreach (var file in files)
        {
            if (row >= maxRowsPerSheet)
            {
                CreateWorksheet();
            }

            row++;

            worksheet.Cell(row, 1).Value = file.Name;
            worksheet.Cell(row, 2).Value = file.RelativePath;
            worksheet.Cell(row, 3).Value = file.Extension;
            worksheet.Cell(row, 4).Value = file.SizeBytes;
            worksheet.Cell(row, 5).Value = file.LastModified;
        }

        workbook.Properties.Title = $"File inventory - {driveName}";
        workbook.SaveAs(outputPath);
    }
}