using ClosedXML.Excel;
using ElectroShop.Api.Shared.Contracts;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ElectroShop.Api.Modules.Admin.Reports;

public sealed record ReportRow(string OrderCode, string Customer, string Status, decimal Amount, DateTime CreatedAt);
public sealed record ReportFile(byte[] Bytes, string ContentType, string FileName);

public abstract class ReportExporterBase(IAdminOrderQueryService orders)
{
    // Template Method: the sequence is fixed; subclasses only choose formatting/export.
    public async Task<ReportFile> ExportAsync(ReportPeriod period, CancellationToken ct)
    {
        var data = await FetchDataAsync(period, ct);
        var formatted = Format(data);
        ct.ThrowIfCancellationRequested();
        return Export(formatted, period, orders.IsDemo);
    }
    protected virtual async Task<IReadOnlyList<AdminOrderDto>> FetchDataAsync(ReportPeriod period, CancellationToken ct)
        => (await orders.GetOrdersAsync(ct)).Where(o => o.CreatedAt >= period.From && o.CreatedAt < period.To).ToArray();
    protected virtual IReadOnlyList<ReportRow> Format(IReadOnlyList<AdminOrderDto> data)
        => data.Select(o => new ReportRow(o.OrderCode, o.CustomerName, StatusLabel(o.Status), o.FinalTotal, o.CreatedAt)).ToArray();
    protected abstract ReportFile Export(IReadOnlyList<ReportRow> rows, ReportPeriod period, bool demo);
    protected static string StatusLabel(string status) => status switch
    { "Pending" => "Chờ duyệt", "Confirmed" => "Đã xác nhận", "Shipping" => "Đang giao", "Delivered" => "Đã giao", "Cancelled" => "Đã hủy", _ => status };
    protected static string PeriodLabel(ReportPeriod period) => $"{period.From:dd/MM/yyyy} – {period.To.AddDays(-1):dd/MM/yyyy}";
    protected static decimal Revenue(IReadOnlyList<ReportRow> rows) => rows.Where(r => r.Status == "Đã giao").Sum(r => r.Amount);
}

public sealed class ExcelReportExporter(IAdminOrderQueryService orders) : ReportExporterBase(orders)
{
    protected override ReportFile Export(IReadOnlyList<ReportRow> rows, ReportPeriod period, bool demo)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Báo cáo đơn hàng");
        sheet.Cell(1, 1).Value = "ELECTROSHOP — BÁO CÁO ĐƠN HÀNG";
        sheet.Range(1, 1, 1, 6).Merge().Style.Font.SetBold().Font.SetFontSize(16);
        sheet.Cell(2, 1).Value = $"{PeriodLabel(period)}{(demo ? " | DỮ LIỆU MẪU" : "")}";
        string[] headers = ["Mã đơn", "Khách hàng", "Trạng thái", "Giá trị (VND)", "Ngày đặt (UTC)"];
        for (var i = 0; i < headers.Length; i++) sheet.Cell(4, i + 1).Value = headers[i];
        sheet.Range(4, 1, 4, 5).Style.Fill.BackgroundColor = XLColor.DarkBlue;
        sheet.Range(4, 1, 4, 5).Style.Font.FontColor = XLColor.White;
        var row = 5;
        foreach (var item in rows)
        {
            // Explicit text cells keep spreadsheet formula payloads inert.
            sheet.Cell(row, 1).Value = item.OrderCode; sheet.Cell(row, 2).Value = item.Customer;
            sheet.Cell(row, 3).Value = item.Status; sheet.Cell(row, 4).Value = item.Amount;
            sheet.Cell(row, 5).Value = item.CreatedAt;
            sheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0";
            sheet.Cell(row, 5).Style.DateFormat.Format = "dd/mm/yyyy hh:mm";
            row++;
        }
        sheet.Cell(row + 1, 1).Value = "Doanh thu (đơn đã giao)";
        sheet.Cell(row + 1, 4).Value = Revenue(rows);
        sheet.Cell(row + 1, 4).Style.NumberFormat.Format = "#,##0";
        sheet.Columns(1, 5).AdjustToContents();
        sheet.SheetView.FreezeRows(4);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"electroshop-{period.From:yyyyMMdd}-{period.To.AddDays(-1):yyyyMMdd}.xlsx");
    }
}

public sealed class PdfReportExporter(IAdminOrderQueryService orders) : ReportExporterBase(orders)
{
    protected override ReportFile Export(IReadOnlyList<ReportRow> rows, ReportPeriod period, bool demo)
    {
        var bytes = Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape()); page.Margin(30);
            page.DefaultTextStyle(style => style.FontSize(11));
            page.Header().Column(column =>
            {
                column.Item().Text("ElectroShop — Báo cáo đơn hàng").Bold().FontSize(20);
                column.Item().Text(PeriodLabel(period));
                if (demo) column.Item().Text("DỮ LIỆU MẪU — Chưa kết nối dịch vụ TV4").FontColor(Colors.Orange.Darken3);
            });
            page.Content().PaddingTop(20).Column(column =>
            {
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(cols => { cols.ConstantColumn(80); cols.RelativeColumn(2); cols.RelativeColumn(); cols.RelativeColumn(); cols.RelativeColumn(); });
                    table.Header(header =>
                    {
                        foreach (var title in new[] { "Mã đơn", "Khách hàng", "Trạng thái", "Giá trị (VND)", "Ngày đặt (UTC)" })
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(7).Text(title).Bold();
                    });
                    foreach (var item in rows)
                        foreach (var value in new[] { item.OrderCode, item.Customer, item.Status, item.Amount.ToString("N0"), item.CreatedAt.ToString("dd/MM/yyyy") })
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(7).Text(value);
                });
                column.Item().PaddingTop(15).Text($"Doanh thu (đơn đã giao): {Revenue(rows):N0} VND").Bold();
            });
            page.Footer().AlignRight().Text(text => { text.Span("Trang "); text.CurrentPageNumber(); text.Span(" / "); text.TotalPages(); });
        })).GeneratePdf();
        return new(bytes, "application/pdf", $"electroshop-{period.From:yyyyMMdd}-{period.To.AddDays(-1):yyyyMMdd}.pdf");
    }
}
