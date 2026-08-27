using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class PeriodReportSummary
    {
        public string StartDate { get; set; } = string.Empty;

        public string EndDate { get; set; } = string.Empty;

        public double? StartingProgressPercent { get; set; }

        public double? EndingProgressPercent { get; set; }

        public double? ProgressChangePercent { get; set; }

        public double TotalFuelUsage { get; set; }

        public double AveragePersonnel { get; set; }

        public double MaximumPersonnel { get; set; }

        public double MinimumPersonnel { get; set; }

        public int ReportCount { get; set; }

        public List<ProgressChange> ProgressChanges { get; set; } = new();

        public List<FuelUsageSummary> FuelUsage { get; set; } = new();

        public List<PeriodActivitySummary> Activities { get; set; } = new();
    }
}