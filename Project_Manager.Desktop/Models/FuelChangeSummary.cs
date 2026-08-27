using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    /// <summary>
    /// Describes how daily fuel consumption changed
    /// across a requested reporting period.
    /// </summary>
    public sealed class FuelChangeSummary
    {
        public string StartDate { get; set; } =
            string.Empty;

        public string EndDate { get; set; } =
            string.Empty;

        public string FuelType { get; set; } =
            string.Empty;

        public int ReportingDays { get; set; }

        /// <summary>
        /// First available report inside the requested period.
        /// </summary>
        public string FirstReportDate { get; set; } =
            string.Empty;

        /// <summary>
        /// Fuel consumed on the first available report day.
        /// Unit: litres.
        /// </summary>
        public double? FirstReportUsage { get; set; }

        /// <summary>
        /// Last available report inside the requested period.
        /// </summary>
        public string LastReportDate { get; set; } =
            string.Empty;

        /// <summary>
        /// Fuel consumed on the last available report day.
        /// Unit: litres.
        /// </summary>
        public double? LastReportUsage { get; set; }

        /// <summary>
        /// Change in daily fuel consumption:
        ///
        /// LastReportUsage - FirstReportUsage
        ///
        /// Positive = daily consumption increased.
        /// Negative = daily consumption decreased.
        /// Unit: litres.
        /// </summary>
        public double? UsageChange { get; set; }

        /// <summary>
        /// Percentage change in daily fuel consumption
        /// from the first report to the last report.
        /// </summary>
        public double? UsageChangePercent { get; set; }

        /// <summary>
        /// Total fuel consumed during the requested period.
        /// Unit: litres.
        /// </summary>
        public double TotalUsage { get; set; }

        public string HighestUsageDate { get; set; } =
            string.Empty;

        /// <summary>
        /// Highest daily fuel consumption.
        /// Unit: litres.
        /// </summary>
        public double? HighestDailyUsage { get; set; }

        public string LowestUsageDate { get; set; } =
            string.Empty;

        /// <summary>
        /// Lowest daily fuel consumption.
        /// Unit: litres.
        /// </summary>
        public double? LowestDailyUsage { get; set; }

        /// <summary>
        /// Daily fuel consumption values used to build
        /// this summary.
        /// </summary>
        public List<DailyFuelUsage> DailyUsage
        {
            get;
            set;
        } = new();
    }

    public sealed class DailyFuelUsage
    {
        public string ReportDate { get; set; } =
            string.Empty;

        /// <summary>
        /// Fuel consumed on this reporting day.
        /// Unit: litres.
        /// </summary>
        public double Usage { get; set; }
    }
}
