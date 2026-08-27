using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace Project_Manager.Desktop.Models
{
    public sealed class AvailableReportRange
    {
        public bool Found { get; set; }

        public string EarliestDate { get; set; } =
            string.Empty;

        public string LatestDate { get; set; } =
            string.Empty;

        public int ReportCount { get; set; }
    }
}
