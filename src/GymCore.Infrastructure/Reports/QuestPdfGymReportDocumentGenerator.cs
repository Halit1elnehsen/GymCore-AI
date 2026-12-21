using System.Globalization;
using GymCore.Application.Analytics;
using GymCore.Application.Reports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GymCore.Infrastructure.Reports;

public sealed class QuestPdfGymReportDocumentGenerator : IGymReportDocumentGenerator
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    static QuestPdfGymReportDocumentGenerator() => QuestPDF.Settings.License = LicenseType.Community;

    public byte[] GenerateSummaryPdf(AnalysisMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);

        using var stream = new MemoryStream();
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(38);
            page.DefaultTextStyle(style => style.FontFamily("Lato").FontSize(10).FontColor(Colors.Grey.Darken4));

            page.Header().Column(column =>
            {
                column.Item().Text("GymCore AI").FontSize(21).Bold().FontColor("#604AE1");
                column.Item().Text("Spor Salonu Yönetim Raporu").FontSize(12).SemiBold();
                column.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
            });

            page.Content().PaddingVertical(18).Column(column =>
            {
                column.Spacing(9);
                column.Item().Text($"Rapor dönemi: {metrics.From.ToString("dd.MM.yyyy", Turkish)} - {metrics.ToInclusive.ToString("dd.MM.yyyy", Turkish)}").SemiBold();
                column.Item().Text($"Oluşturulma tarihi: {metrics.Today.ToString("dd.MM.yyyy", Turkish)}").FontColor(Colors.Grey.Darken1);
                column.Item().PaddingTop(8).Text("İşletme Özeti").FontSize(14).Bold().FontColor("#30276F");

                AddMetric(column, "Aktif üyeler", metrics.ActiveMemberCountToday.ToString("N0", Turkish));
                AddMetric(column, "Önümüzdeki 7 günde bitecek üyelikler", metrics.ExpiringNext7Days.ToString("N0", Turkish));
                AddMetric(column, "Dönem tahsilatı", metrics.CollectionsInRangeTry.ToString("C2", Turkish));
                AddMetric(column, "Dönem giriş sayısı", metrics.VisitsInRange.ToString("N0", Turkish));
                AddMetric(column, "Dönem içinde oluşturulan üyelikler", metrics.NewMembershipsInRange.ToString("N0", Turkish));
                AddMetric(column, "Güncel kalan borç", metrics.OutstandingBalanceTodayTry.ToString("C2", Turkish));

                column.Item().PaddingTop(12).Text("Bu rapor GymCore PostgreSQL veritabanındaki toplu ölçülerden oluşturulmuştur. Üye adı, iletişim bilgisi veya ödeme satırı içermez.")
                    .FontColor(Colors.Grey.Darken1);
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("GymCore AI | Yerel rapor | Sayfa ");
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        })).GeneratePdf(stream);

        return stream.ToArray();
    }

    private static void AddMetric(ColumnDescriptor column, string label, string value)
    {
        column.Item()
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(8)
            .Row(row =>
            {
                row.RelativeItem().Text(label).SemiBold();
                row.ConstantItem(150).AlignRight().Text(value).FontColor("#30276F");
            });
    }
}
