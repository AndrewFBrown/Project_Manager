using Project_Manager.Desktop.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.IO;

namespace Project_Manager.Desktop.Services
{
    public sealed class ReportPdfService
    {
        public void Generate(
            ReportPdfData data,
            ReportPdfChartFiles charts,
            string outputPath)
        {
            Document
                .Create(document =>
                {
                    document.Page(page =>
                    {
                        page.Size(PageSizes.A4.Landscape());
                        page.Margin(24);

                        page.DefaultTextStyle(
                            style =>
                                style
                                    .FontSize(9)
                                    .FontColor(Colors.Grey.Darken3));

                        page.Header()
                            .Element(container =>
                                ComposeHeader(
                                    container,
                                    data));

                        page.Content()
                            .PaddingVertical(12)
                            .Column(column =>
                            {
                                column.Spacing(14);

                                column.Item()
                                    .Element(container =>
                                        ComposeSummary(
                                            container,
                                            data));

                                column.Item()
                                    .Element(container =>
                                        ComposeProgressCharts(
                                            container,
                                            data,
                                            charts));

                                column.Item()
                                    .PageBreak();

                                column.Item()
                                    .Element(container =>
                                        ComposeFuelCharts(
                                            container,
                                            data,
                                            charts));

                                column.Item()
                                    .PageBreak();

                                column.Item()
                                    .Element(container =>
                                        ComposeFuelTable(
                                            container,
                                            data));

                                column.Item()
                                    .PageBreak();

                                column.Item()
                                    .Element(container =>
                                        ComposeFinancialTable(
                                            container,
                                            data));
                            });

                        page.Footer()
                            .DefaultTextStyle(
                                style =>
                                    style
                                        .FontSize(8)
                                        .FontColor(Colors.Grey.Medium))
                            .AlignCenter()
                            .Text(text =>
                            {
                                text.Span("Generated ");

                                text.Span(
                                    data.GeneratedAt.ToString(
                                        "yyyy-MM-dd HH:mm"));

                                text.Span("   |   Page ");
                                text.CurrentPageNumber();

                                text.Span(" of ");
                                text.TotalPages();
                            });
                    });
                })
                .GeneratePdf(outputPath);
        }

        private static void ComposeHeader(
            IContainer container,
            ReportPdfData data)
        {
            container
                .BorderBottom(1)
                .BorderColor(Colors.Grey.Lighten1)
                .PaddingBottom(10)
                .Row(row =>
                {
                    row.RelativeItem()
                        .Column(column =>
                        {
                            column.Item()
                                .Text(
                                    string.IsNullOrWhiteSpace(
                                        data.ProjectName)
                                        ? "Project Report"
                                        : data.ProjectName)
                                .FontSize(20)
                                .SemiBold()
                                .FontColor(
                                    Colors.Blue.Darken3);

                            column.Item()
                                .PaddingTop(3)
                                .Text(
                                    "Project Progress and Cost Report")
                                .FontSize(11)
                                .FontColor(
                                    Colors.Grey.Darken1);
                        });

                    row.ConstantItem(220)
                        .AlignRight()
                        .Column(column =>
                        {
                            column.Item()
                                .AlignRight()
                                .Text(
                                    $"Period: " +
                                    $"{data.StartDate:yyyy-MM-dd} " +
                                    $"to " +
                                    $"{data.EndDate:yyyy-MM-dd}")
                                .SemiBold();

                            column.Item()
                                .PaddingTop(3)
                                .AlignRight()
                                .Text(
                                    $"Generated: " +
                                    $"{data.GeneratedAt:yyyy-MM-dd HH:mm}");
                        });
                });
        }

        private static void ComposeSummary(
            IContainer container,
            ReportPdfData data)
        {
            container
                .Background(Colors.Grey.Lighten4)
                .Border(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(12)
                .Column(column =>
                {
                    column.Spacing(6);

                    column.Item()
                        .Text("Reporting Summary")
                        .FontSize(14)
                        .SemiBold();

                    column.Item()
                        .Text(
                            string.IsNullOrWhiteSpace(
                                data.PeriodSummaryText)
                                ? "No reporting summary is available."
                                : data.PeriodSummaryText)
                        .LineHeight(1.25f);

                    if (!string.IsNullOrWhiteSpace(
                            data.FinancialSummaryText))
                    {
                        column.Item()
                            .PaddingTop(6)
                            .Text("Financial Summary")
                            .FontSize(12)
                            .SemiBold();

                        column.Item()
                            .Text(
                                data.FinancialSummaryText)
                            .LineHeight(1.25f);
                    }
                });
        }

        private static void ComposeProgressCharts(
            IContainer container,
            ReportPdfData data,
            ReportPdfChartFiles charts)
        {
            container.Column(column =>
            {
                column.Spacing(8);

                column.Item()
                    .Text("Overall Project Progress")
                    .FontSize(15)
                    .SemiBold();

                if (!string.IsNullOrWhiteSpace(
                        data.ProgressStatusText))
                {
                    column.Item()
                        .Text(data.ProgressStatusText)
                        .FontSize(9)
                        .FontColor(
                            Colors.Grey.Darken1);
                }

                column.Item()
                    .Row(row =>
                    {
                        row.ConstantItem(260)
                            .Height(260)
                            .Element(chartContainer =>
                                AddImage(
                                    chartContainer,
                                    charts
                                        .OverallProgressPiePath));

                        row.ConstantItem(12);

                        row.RelativeItem(3)
                            .Height(260)
                            .Element(chartContainer =>
                                AddImage(
                                    chartContainer,
                                    charts
                                        .OverallProgressTrendPath));
                    });
            });
        }

        private static void ComposeFuelCharts(
            IContainer container,
            ReportPdfData data,
            ReportPdfChartFiles charts)
        {
            container.Column(column =>
            {
                column.Spacing(8);

                column.Item()
                    .Text("Daily Fuel Performance")
                    .FontSize(15)
                    .SemiBold();

                if (!string.IsNullOrWhiteSpace(
                        data.FuelChartStatusText))
                {
                    column.Item()
                        .Text(data.FuelChartStatusText)
                        .FontSize(9)
                        .FontColor(
                            Colors.Grey.Darken1);
                }

                column.Item()
                    .Row(row =>
                    {
                        row.RelativeItem()
                            .Height(245)
                            .Element(chartContainer =>
                                AddImage(
                                    chartContainer,
                                    charts.DailyFuelUsagePath));

                        row.ConstantItem(12);

                        row.RelativeItem()
                            .Height(245)
                            .Element(chartContainer =>
                                AddImage(
                                    chartContainer,
                                    charts.DailyFuelCostPath));
                    });
            });
        }

        private static void AddImage(
            IContainer container,
            string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) ||
                !File.Exists(imagePath))
            {
                container
                    .Border(1)
                    .BorderColor(Colors.Grey.Lighten2)
                    .AlignCenter()
                    .AlignMiddle()
                    .Text("Chart unavailable")
                    .FontColor(Colors.Grey.Medium);

                return;
            }

            container
                .Image(imagePath)
                .FitArea();
        }

        private static void ComposeFuelTable(
            IContainer container,
            ReportPdfData data)
        {
            container.Column(column =>
            {
                column.Spacing(8);

                column.Item()
                    .Text("Fuel Usage and Cost by Equipment")
                    .FontSize(15)
                    .SemiBold();

                if (data.FuelCosts is null ||
                    data.FuelCosts.Count == 0)
                {
                    column.Item()
                        .Text(
                            "No fuel cost records were found.");

                    return;
                }

                column.Item()
                    .Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2.2f);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1.1f);
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell()
                                .Element(HeaderCellStyle)
                                .Text("Equipment")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .Text("Fuel Type")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Usage (L)")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Avg Price/L")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Cost (SGD)")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Missing Map")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Missing Price")
                                .SemiBold()
                                .FontSize(8);
                        });

                        foreach (
                            FuelCostSummaryRow row
                            in data.FuelCosts)
                        {
                            table.Cell()
                                .Element(BodyCellStyle)
                                .Text(DisplayText(
                                    row.EquipmentName))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .Text(DisplayText(
                                    row.FuelType))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.TotalFuelUsage
                                        .ToString("N2"))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.AveragePricePerLitre
                                        ?.ToString("N4")
                                    ?? "-")
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.TotalFuelCost
                                        .ToString("N2"))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.MissingMappingRecords
                                        .ToString())
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.MissingPriceRecords
                                        .ToString())
                                .FontSize(8);
                        }
                    });
            });
        }

        private static void ComposeFinancialTable(
            IContainer container,
            ReportPdfData data)
        {
            container.Column(column =>
            {
                column.Spacing(8);

                column.Item()
                    .Text("Progress Valuation")
                    .FontSize(15)
                    .SemiBold();

                if (data.FinancialItems is null ||
                    data.FinancialItems.Count == 0)
                {
                    column.Item()
                        .Text(
                            "No financial progress records were found.");

                    return;
                }

                column.Item()
                    .Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1.1f);
                            columns.RelativeColumn(1.4f);
                            columns.RelativeColumn(2.4f);
                            columns.RelativeColumn(0.8f);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1.1f);
                            columns.RelativeColumn(1.1f);
                            columns.RelativeColumn(1.1f);
                        });

                        table.Header(header =>
                        {
                            header.Cell()
                                .Element(HeaderCellStyle)
                                .Text("Code")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .Text("Area")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .Text("Activity")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .Text("Unit")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Period Qty")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Revenue")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Budget Cost")
                                .SemiBold()
                                .FontSize(8);

                            header.Cell()
                                .Element(HeaderCellStyle)
                                .AlignRight()
                                .Text("Margin")
                                .SemiBold()
                                .FontSize(8);
                        });

                        foreach (
                            ProgressFinancialItem row
                            in data.FinancialItems)
                        {
                            table.Cell()
                                .Element(BodyCellStyle)
                                .Text(DisplayText(
                                    row.WorkCode))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .Text(DisplayText(
                                    row.Area))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .Text(DisplayText(
                                    row.Activity))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .Text(DisplayText(
                                    row.Unit))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.PeriodQuantity
                                        .ToString("N2"))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.PeriodRevenue
                                        .ToString("N2"))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.PeriodBudgetCost
                                        .ToString("N2"))
                                .FontSize(8);

                            table.Cell()
                                .Element(BodyCellStyle)
                                .AlignRight()
                                .Text(
                                    row.BudgetedMargin
                                        .ToString("N2"))
                                .FontSize(8);
                        }
                    });
            });
        }

        private static IContainer HeaderCellStyle(
            IContainer container)
        {
            return container
                .Background(Colors.Blue.Lighten4)
                .Border(0.5f)
                .BorderColor(Colors.Grey.Lighten1)
                .Padding(5);
        }

        private static IContainer BodyCellStyle(
            IContainer container)
        {
            return container
                .BorderBottom(0.5f)
                .BorderColor(Colors.Grey.Lighten2)
                .PaddingVertical(4)
                .PaddingHorizontal(5);
        }

        private static string DisplayText(
            string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? "-"
                : value;
        }
    }
}