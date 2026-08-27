using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class OverallProgressPoint
    {
        public DateTime ReportDate { get; set; }

        public double EarnedValue { get; set; }

        public double TotalContractValue { get; set; }

        public double ProgressPercent { get; set; }

        public int MissingRateCount { get; set; }
    }
}
