using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class ProjectStatusSummary
    {
        public bool Found { get; set; }

        public string EarliestReportDate { get; set; } =
            string.Empty;

        public string LatestReportDate { get; set; } =
            string.Empty;

        public string LatestReportNumber { get; set; } =
            string.Empty;

        public int ReportCount { get; set; }

        public double? CurrentProgress { get; set; }

        public double? ProgressChangeAcrossAvailableReports { get; set; }

        public double CurrentPersonnel { get; set; }

        public double LatestFuelUsage { get; set; }

        public double LatestFuelCost { get; set; }

        public double AvailableRangeFuelUsage { get; set; }

        public double AvailableRangeFuelCost { get; set; }

        public double AvailableRangeRevenue { get; set; }

        public double AvailableRangeBudgetCost { get; set; }

        public double AvailableRangeMargin { get; set; }

        public int MissingRateCount { get; set; }

        public int MissingFuelMappings { get; set; }

        public int MissingFuelPrices { get; set; }

        public bool HasDataWarnings =>
            MissingRateCount > 0 ||
            MissingFuelMappings > 0 ||
            MissingFuelPrices > 0;
    }
}