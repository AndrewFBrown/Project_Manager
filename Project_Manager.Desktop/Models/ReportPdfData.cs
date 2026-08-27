using System;
using System.Collections.Generic;

namespace Project_Manager.Desktop.Models
{
    public sealed class ReportPdfData
    {
        public string ProjectName { get; set; } =
            "Project Report";

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public DateTime GeneratedAt { get; set; } =
            DateTime.Now;

        public string PeriodSummaryText { get; set; } =
            string.Empty;

        public string ProgressStatusText { get; set; } =
            string.Empty;

        public string FuelChartStatusText { get; set; } =
            string.Empty;

        public string FinancialSummaryText { get; set; } =
            string.Empty;

        public List<FuelCostSummaryRow> FuelCosts
        {
            get;
            set;
        } = new();

        public List<ProgressFinancialItem> FinancialItems
        {
            get;
            set;
        } = new();
    }

    public sealed class ReportPdfChartFiles
    {
        public string OverallProgressPiePath
        {
            get;
            set;
        } = string.Empty;

        public string OverallProgressTrendPath
        {
            get;
            set;
        } = string.Empty;

        public string DailyFuelUsagePath
        {
            get;
            set;
        } = string.Empty;

        public string DailyFuelCostPath
        {
            get;
            set;
        } = string.Empty;
    }
}