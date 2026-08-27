using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class DailyProgressChange
    {
        public string ReportDate { get; set; } =
            string.Empty;

        public double CumulativeProgress { get; set; }

        public double? DailyProgress { get; set; }
    }
}