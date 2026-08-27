using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace Project_Manager.Desktop.Models
{
    public sealed class ProgressSummary
    {
        public string StartDate { get; set; } =
            string.Empty;

        public string EndDate { get; set; } =
            string.Empty;

        public int ReportingDays { get; set; }

        /// <summary>
        /// Date of the latest available report before
        /// the requested start date.
        /// </summary>
        public string BaselineDate { get; set; } =
            string.Empty;

        /// <summary>
        /// Cumulative project progress recorded on the
        /// baseline report.
        /// </summary>
        public double? BaselineCumulativeProgress
        {
            get;
            set;
        }

        /// <summary>
        /// Date of the first report inside the requested period.
        /// </summary>
        public string FirstRequestedReportDate
        {
            get;
            set;
        } = string.Empty;

        /// <summary>
        /// Cumulative project progress recorded on the
        /// first report inside the requested period.
        /// </summary>
        public double? FirstRequestedReportCumulativeProgress
        {
            get;
            set;
        }

        /// <summary>
        /// Date of the last report inside the requested period.
        /// </summary>
        public string LastRequestedReportDate
        {
            get;
            set;
        } = string.Empty;

        /// <summary>
        /// Cumulative project progress recorded on the
        /// last report inside the requested period.
        /// </summary>
        public double? LastRequestedReportCumulativeProgress
        {
            get;
            set;
        }

        /// <summary>
        /// Progress achieved during the requested period.
        ///
        /// This is calculated as:
        ///
        /// last requested cumulative progress
        /// -
        /// baseline cumulative progress
        /// </summary>
        public double? ProgressAchievedDuringPeriod
        {
            get;
            set;
        }

        /// <summary>
        /// Highest cumulative progress recorded inside
        /// the requested period.
        /// </summary>
        public double? HighestProgress { get; set; }

        public string HighestProgressDate { get; set; } =
            string.Empty;

        /// <summary>
        /// Lowest cumulative progress recorded inside
        /// the requested period.
        /// </summary>
        public double? LowestProgress { get; set; }

        public string LowestProgressDate { get; set; } =
            string.Empty;

        /// <summary>
        /// Daily progress changes for each report in
        /// the requested period.
        ///
        /// Each day's progress is compared with the
        /// immediately previous available report.
        /// </summary>
        public List<DailyProgressChange> DailyChanges
        {
            get;
            set;
        } = new();
    }
}