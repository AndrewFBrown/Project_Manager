using Microsoft.Win32;
using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Services;
using ScottPlot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;

namespace Project_Manager.Desktop
{
    public partial class MainWindow
    {
        private ReportPdfData? _currentReportPdfData;

        private void GenerateReportButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _currentReportPdfData = null;
            ExportPdfButton.IsEnabled = false;

            if (!ReportStartDatePicker.SelectedDate.HasValue ||
                !ReportEndDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show(
                    "Please select both the start date and end date.",
                    "Missing Dates",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            DateTime startDate =
                ReportStartDatePicker.SelectedDate.Value.Date;

            DateTime endDate =
                ReportEndDatePicker.SelectedDate.Value.Date;

            if (startDate > endDate)
            {
                MessageBox.Show(
                    "The start date cannot be later than the end date.",
                    "Invalid Date Range",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            string startText =
                startDate.ToString("yyyy-MM-dd");

            string endText =
                endDate.ToString("yyyy-MM-dd");

            var dailyFuelPoints =
            _fuelRepository.GetDailyFuelChartPoints(
                DatabaseService.DefaultProjectId,
                startText,
                endText);

            DrawDailyFuelCharts(
                dailyFuelPoints,
                startDate,
                endDate);

            int missingDailyFuelMappings =
    dailyFuelPoints.Sum(
        item => item.MissingMappingRecords);

            int missingDailyFuelPrices =
                dailyFuelPoints.Sum(
                    item => item.MissingPriceRecords);

            if (dailyFuelPoints.Count == 0)
            {
                FuelChartStatusTextBlock.Text =
                    "No fuel records were found for the selected period.";
            }
            else if (missingDailyFuelMappings == 0 &&
                     missingDailyFuelPrices == 0)
            {
                FuelChartStatusTextBlock.Text =
                    $"{dailyFuelPoints.Count} reporting day(s) displayed. " +
                    "All recorded fuel usage has a mapped fuel type " +
                    "and an applicable period price.";
            }
            else
            {
                FuelChartStatusTextBlock.Text =
                    $"{dailyFuelPoints.Count} reporting day(s) displayed. " +
                    $"Missing equipment mappings: " +
                    $"{missingDailyFuelMappings}. " +
                    $"Missing applicable prices: " +
                    $"{missingDailyFuelPrices}.";
            }

            var progressTrend =
                _workItemRepository.GetOverallProgressTrend(
                    DatabaseService.DefaultProjectId,
                    startText,
                    endText);

            DrawProgressCharts(
                progressTrend,
                startDate,
                endDate);

            int chartMissingRateCount =
    progressTrend.Count == 0
        ? 0
        : progressTrend.Max(
            item => item.MissingRateCount);

            if (progressTrend.Count == 0)
            {
                ProgressChartStatusTextBlock.Text =
                    "No progress records were found for the selected period.";
            }
            else if (chartMissingRateCount == 0)
            {
                ProgressChartStatusTextBlock.Text =
                    "Overall progress is weighted using the assigned revenue rates.";
            }
            else
            {
                ProgressChartStatusTextBlock.Text =
                    $"Warning: {chartMissingRateCount} work items do not have an " +
                    "applicable revenue rate. The charts currently include " +
                    "rated work items only.";
            }

            var personnel =
                _dailyReportRepository
                    .GetPersonnelPeriodStatistics(
                        DatabaseService.DefaultProjectId,
                        startText,
                        endText);

            var fuelCostRows =
    _fuelRepository.GetPeriodFuelCosts(
        DatabaseService.DefaultProjectId,
        startText,
        endText);

            FuelUsageDataGrid.ItemsSource =
                fuelCostRows;

            double totalFuelUsage =
                fuelCostRows.Sum(
                    item => item.TotalFuelUsage);

            double pricedFuelUsage =
                fuelCostRows.Sum(
                    item => item.PricedFuelUsage);

            double totalFuelCost =
                fuelCostRows.Sum(
                    item => item.TotalFuelCost);

            int missingFuelMappings =
                fuelCostRows.Sum(
                    item => item.MissingMappingRecords);

            int missingFuelPrices =
                fuelCostRows.Sum(
                    item => item.MissingPriceRecords);

            PeriodSummaryTextBlock.Text =
                $"Reporting period: {startText} to {endText}\n" +
                $"Daily reports included: {personnel.ReportCount}\n" +
                $"Total fuel usage: {totalFuelUsage:N2} L\n" +
                $"Fuel usage with price: {pricedFuelUsage:N2} L\n" +
                $"Calculated fuel cost: SGD {totalFuelCost:N2}\n" +
                $"Average daily personnel: {personnel.AveragePersonnel:N2}\n" +
                $"Highest daily personnel: {personnel.MaximumPersonnel:N0}\n" +
                $"Lowest daily personnel: {personnel.MinimumPersonnel:N0}\n" +
                $"Fuel records missing equipment mapping: {missingFuelMappings}\n" +
                $"Fuel records missing period price: {missingFuelPrices}";

            var financialItems =
    _workItemRepository.GetPeriodFinancialProgress(
        DatabaseService.DefaultProjectId,
        startText,
        endText);

            FinancialProgressDataGrid.ItemsSource =
                financialItems;
            double totalRevenue =
    financialItems.Sum(
        item => item.PeriodRevenue);

            double totalBudgetCost =
                financialItems.Sum(
                    item => item.PeriodBudgetCost);

            double totalMargin =
                financialItems.Sum(
                    item => item.BudgetedMargin);

            int financialMissingRateCount =
                financialItems.Count(
                    item => !item.HasRate);

            int negativeChangeCount =
                financialItems.Count(
                    item => item.PeriodQuantity < 0);
            FinancialSummaryTextBlock.Text =
    $"Earned revenue: SGD {totalRevenue:N2}\n" +
    $"Budgeted cost: SGD {totalBudgetCost:N2}\n" +
    $"Budgeted margin: SGD {totalMargin:N2}\n" +
    $"Items without rates: {financialMissingRateCount}\n" +
    $"Negative progress changes requiring review: " +
    $"{negativeChangeCount}";

            _currentReportPdfData =
    new ReportPdfData
    {
        ProjectName =
            "Shore Protection Project",

        StartDate =
            startDate,

        EndDate =
            endDate,

        GeneratedAt =
            DateTime.Now,

        PeriodSummaryText =
            PeriodSummaryTextBlock.Text,

        ProgressStatusText =
            ProgressChartStatusTextBlock.Text,

        FuelChartStatusText =
            FuelChartStatusTextBlock.Text,

        FinancialSummaryText =
            FinancialSummaryTextBlock.Text,

        FuelCosts =
            fuelCostRows.ToList(),

        FinancialItems =
            financialItems.ToList()
    };

            ExportPdfButton.IsEnabled = true;
        }

        private void DrawProgressCharts(
            List<OverallProgressPoint> trend,
            DateTime startDate,
            DateTime endDate)
        {
            DrawOverallProgressPie(
                trend);

            DrawOverallProgressTrend(
                trend,
                startDate,
                endDate);
        }

        private static void SetSelectedDateRange(
            ScottPlot.Plot plot,
            DateTime startDate,
            DateTime endDate)
        {
            DateTime rangeStart =
                startDate.Date;

            DateTime rangeEnd =
                endDate.Date;

            // A one-day report needs some horizontal width,
            // otherwise the X-axis would have identical limits.
            if (rangeStart == rangeEnd)
            {
                rangeStart =
                    rangeStart.AddHours(-12);

                rangeEnd =
                    rangeEnd.AddHours(12);
            }

            plot.Axes.DateTimeTicksBottom();

            plot.Axes.SetLimitsX(
                rangeStart.ToOADate(),
                rangeEnd.ToOADate());
        }

        private void DrawOverallProgressPie(
    List<OverallProgressPoint> trend)
        {
            // Reset removes old titles, axis labels,
            // legends and plotted data.
            OverallProgressPiePlot.Reset();

            var plot =
                OverallProgressPiePlot.Plot;

            OverallProgressPoint? latest =
                trend.LastOrDefault();

            if (latest is null ||
                latest.TotalContractValue <= 0)
            {
                plot.Axes.Frameless();
                plot.HideGrid();
                plot.HideLegend();

                OverallProgressPiePlot.Refresh();
                return;
            }

            double completed =
                Math.Clamp(
                    latest.ProgressPercent,
                    0,
                    100);

            double remaining =
                100 - completed;

            var pie =
                plot.Add.Pie(
                    new double[]
                    {
                completed,
                remaining
                    });

            pie.DonutFraction =
                0.55;

            pie.SliceLabelDistance =
                0.55;

            pie.ManageAxisLimits =
                true;

            pie.Padding =
                0.15;

            pie.Slices[0].Label =
                $"Completed\n{completed:N1}%";

            pie.Slices[0].LegendText =
                "Completed";

            pie.Slices[1].Label =
                $"Remaining\n{remaining:N1}%";

            pie.Slices[1].LegendText =
                "Remaining";

            // The labels already identify both portions,
            // so an additional legend only wastes space.
            plot.HideLegend();

            plot.Axes.Frameless();
            plot.HideGrid();

            OverallProgressPiePlot.Refresh();
        }

        private void DrawOverallProgressTrend(
    List<OverallProgressPoint> trend,
    DateTime startDate,
    DateTime endDate)
        {
            OverallProgressTrendPlot.Reset();

            var plot =
                OverallProgressTrendPlot.Plot;

            List<OverallProgressPoint> validTrend =
                trend
                    .Where(item =>
                        item.TotalContractValue > 0)
                    .OrderBy(item =>
                        item.ReportDate)
                    .ToList();

            if (validTrend.Count == 0)
            {
                plot.Axes.Frameless();
                plot.HideGrid();
                plot.HideLegend();

                // Still show the selected reporting range.
                SetSelectedDateRange(
                    plot,
                    startDate,
                    endDate);

                OverallProgressTrendPlot.Refresh();
                return;
            }

            DateTime[] dates =
                validTrend
                    .Select(item =>
                        item.ReportDate)
                    .ToArray();

            double[] percentages =
                validTrend
                    .Select(item =>
                        Math.Clamp(
                            item.ProgressPercent,
                            0,
                            100))
                    .ToArray();

            var line =
                plot.Add.Scatter(
                    dates,
                    percentages);

            line.LegendText =
                "Overall progress";

            plot.YLabel(
                "Progress (%)");

            double minimumProgress =
                percentages.Min();

            double maximumProgress =
                percentages.Max();

            double progressRange =
                maximumProgress -
                minimumProgress;

            double verticalPadding =
                progressRange <= 0
                    ? 0.5
                    : Math.Max(
                        0.1,
                        progressRange * 0.15);

            double yMinimum =
                Math.Max(
                    0,
                    minimumProgress -
                    verticalPadding);

            double yMaximum =
                Math.Min(
                    100,
                    maximumProgress +
                    verticalPadding);

            if (yMaximum <= yMinimum)
            {
                yMaximum =
                    Math.Min(
                        100,
                        yMinimum + 1);
            }

            plot.Axes.SetLimitsY(
                yMinimum,
                yMaximum);

            // Force the chart to display the exact selected period.
            SetSelectedDateRange(
                plot,
                startDate,
                endDate);

            plot.HideLegend();

            OverallProgressTrendPlot.Refresh();
        }

        private void DrawDailyFuelCharts(
            List<DailyFuelChartPoint> points,
            DateTime startDate,
            DateTime endDate)
        {
            DrawDailyFuelUsageChart(
                points,
                startDate,
                endDate);

            DrawDailyFuelCostChart(
                points,
                startDate,
                endDate);
        }

        private void DrawDailyFuelUsageChart(
            List<DailyFuelChartPoint> points,
            DateTime startDate,
            DateTime endDate)
        {
            DailyFuelUsagePlot.Reset();

            var plot =
                DailyFuelUsagePlot.Plot;

            if (points.Count == 0)
            {
                plot.Title(
                    "No daily fuel-usage data");

                SetSelectedDateRange(
                    plot,
                    startDate,
                    endDate);

                plot.Axes.SetLimitsY(
                    0,
                    1);

                DailyFuelUsagePlot.Refresh();
                return;
            }

            List<DailyFuelChartPoint> orderedPoints =
                points
                    .OrderBy(item =>
                        item.ReportDate)
                    .ToList();

            DateTime[] dates =
                orderedPoints
                    .Select(item =>
                        item.ReportDate)
                    .ToArray();

            double[] diesel =
                orderedPoints
                    .Select(item =>
                        item.DieselUsage)
                    .ToArray();

            double[] mgo =
                orderedPoints
                    .Select(item =>
                        item.MgoUsage)
                    .ToArray();

            double[] petrol =
                orderedPoints
                    .Select(item =>
                        item.PetrolUsage)
                    .ToArray();

            if (diesel.Any(value => value > 0))
            {
                var dieselLine =
                    plot.Add.Scatter(
                        dates,
                        diesel);

                dieselLine.LegendText =
                    "Diesel";
            }

            if (mgo.Any(value => value > 0))
            {
                var mgoLine =
                    plot.Add.Scatter(
                        dates,
                        mgo);

                mgoLine.LegendText =
                    "MGO";
            }

            if (petrol.Any(value => value > 0))
            {
                var petrolLine =
                    plot.Add.Scatter(
                        dates,
                        petrol);

                petrolLine.LegendText =
                    "Petrol";
            }

            plot.Title(
                "Fuel usage per day");

            plot.XLabel(
                "Report date");

            plot.YLabel(
                "Fuel usage (L)");

            double maximumUsage =
                orderedPoints.Max(
                    item =>
                        Math.Max(
                            item.DieselUsage,
                            Math.Max(
                                item.MgoUsage,
                                item.PetrolUsage)));

            double yMaximum =
                maximumUsage <= 0
                    ? 1
                    : maximumUsage * 1.10;

            plot.Axes.SetLimitsY(
                0,
                yMaximum);

            SetSelectedDateRange(
                plot,
                startDate,
                endDate);

            plot.ShowLegend();

            DailyFuelUsagePlot.Refresh();
        }

        private void DrawDailyFuelCostChart(
    List<DailyFuelChartPoint> points,
    DateTime startDate,
    DateTime endDate)
        {
            DailyFuelCostPlot.Reset();

            var plot =
                DailyFuelCostPlot.Plot;

            plot.Axes.ContinuouslyAutoscale =
                false;

            plot.Axes.Rules.Clear();

            // DateTimeTicksBottom replaces the old bottom axis
            // and returns the new DateTime axis.
            var dateAxis =
                plot.Axes.DateTimeTicksBottom();

            var valueAxis =
                plot.Axes.Left;

            plot.Title(
                "Fuel cost per day");

            plot.XLabel(
                "Report date");

            plot.YLabel(
                "Cost (SGD)");

            List<DailyFuelChartPoint> visiblePoints =
                points
                    .Where(item =>
                        item.ReportDate.Date >= startDate.Date &&
                        item.ReportDate.Date <= endDate.Date)
                    .OrderBy(item =>
                        item.ReportDate)
                    .ToList();

            double xMinimum =
                startDate.Date.ToOADate();

            double xMaximum =
                endDate.Date.ToOADate();

            // Avoid a zero-width axis for one-day reports.
            if (xMaximum <= xMinimum)
            {
                xMaximum =
                    startDate.Date
                        .AddDays(1)
                        .ToOADate();
            }

            double yMaximum =
                1;

            if (visiblePoints.Count > 0)
            {
                DateTime[] dates =
                    visiblePoints
                        .Select(item =>
                            item.ReportDate.Date)
                        .ToArray();

                double[] costs =
                    visiblePoints
                        .Select(item =>
                            Math.Max(
                                0,
                                item.TotalFuelCost))
                        .ToArray();

                var costLine =
                    plot.Add.Scatter(
                        dates,
                        costs);

                // Bind the line to the exact axes
                // that will be locked below.
                costLine.Axes.XAxis =
                    dateAxis;

                costLine.Axes.YAxis =
                    valueAxis;

                costLine.LegendText =
                    "Fuel cost";

                double maximumCost =
                    costs
                        .Where(double.IsFinite)
                        .DefaultIfEmpty(0)
                        .Max();

                yMaximum =
                    maximumCost <= 0
                        ? 1
                        : Math.Ceiling(
                            maximumCost * 1.10 / 100)
                          * 100;

                plot.ShowLegend();
            }
            else
            {
                plot.HideLegend();
            }

            // Set the required visible range.
            plot.Axes.SetLimits(
                xMinimum,
                xMaximum,
                0,
                yMaximum,
                dateAxis,
                valueAxis);

            // Lock both axes so Refresh() and SavePng()
            // cannot autoscale them afterward.
            plot.Axes.Rules.Add(
                new ScottPlot.AxisRules.LockedHorizontal(
                    dateAxis,
                    xMinimum,
                    xMaximum));

            plot.Axes.Rules.Add(
                new ScottPlot.AxisRules.LockedVertical(
                    valueAxis,
                    0,
                    yMaximum));

            DailyFuelCostPlot.Refresh();
        }

        private void ExportPdfButton_Click(
    object sender,
    RoutedEventArgs e)
        {
            if (_currentReportPdfData is null)
            {
                MessageBox.Show(
                    "Please generate a report preview first.",
                    "No Preview",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var dialog =
                new SaveFileDialog
                {
                    Title =
                        "Export Project Report",

                    Filter =
                        "PDF Files (*.pdf)|*.pdf",

                    DefaultExt =
                        ".pdf",

                    AddExtension =
                        true,

                    FileName =
                        $"Project_Report_" +
                        $"{_currentReportPdfData.StartDate:yyyyMMdd}_" +
                        $"{_currentReportPdfData.EndDate:yyyyMMdd}.pdf"
                };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            string temporaryDirectory =
                Path.Combine(
                    Path.GetTempPath(),
                    "ProjectManagerPdf",
                    Guid.NewGuid().ToString());

            Directory.CreateDirectory(
                temporaryDirectory);

            string piePath =
                Path.Combine(
                    temporaryDirectory,
                    "overall-progress.png");

            string trendPath =
                Path.Combine(
                    temporaryDirectory,
                    "progress-trend.png");

            string fuelUsagePath =
                Path.Combine(
                    temporaryDirectory,
                    "daily-fuel-usage.png");

            string fuelCostPath =
                Path.Combine(
                    temporaryDirectory,
                    "daily-fuel-cost.png");

            try
            {
                // Export the charts currently shown in the preview.
                OverallProgressPiePlot.Plot.SavePng(
                piePath,
                700,
                700);

                OverallProgressTrendPlot.Plot.SavePng(
                    trendPath,
                    1400,
                    700);

                DailyFuelUsagePlot.Plot.SavePng(
                    fuelUsagePath,
                    1100,
                    620);

                DailyFuelCostPlot.Plot.SavePng(
                    fuelCostPath,
                    1100,
                    620);

                var chartFiles =
        new ReportPdfChartFiles
        {
            OverallProgressPiePath =
                piePath,

            OverallProgressTrendPath =
                trendPath,

            DailyFuelUsagePath =
                fuelUsagePath,

            DailyFuelCostPath =
                fuelCostPath
        };

                var pdfService =
                    new ReportPdfService();

                pdfService.Generate(
                    _currentReportPdfData,
                    chartFiles,
                    dialog.FileName);

                MessageBoxResult openResult =
                    MessageBox.Show(
                        "The PDF report was generated successfully.\n\n" +
                        "Open it now?",
                        "PDF Created",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Information);

                if (openResult ==
                    MessageBoxResult.Yes)
                {
                    Process.Start(
                        new ProcessStartInfo
                        {
                            FileName =
                                dialog.FileName,

                            UseShellExecute =
                                true
                        });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to generate the PDF report.\n\n" +
                    $"{ex.Message}",
                    "PDF Export Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(
                            temporaryDirectory))
                    {
                        Directory.Delete(
                            temporaryDirectory,
                            true);
                    }
                }
                catch
                {
                    // A temporary chart file may still be held
                    // briefly by the PDF or image library.
                }
            }
        }
    }
}