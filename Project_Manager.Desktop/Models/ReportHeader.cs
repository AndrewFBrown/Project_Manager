using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public class ReportHeader
    {
        public string ReportNo { get; set; } = string.Empty;

        public string ProjectStartDate { get; set; } = string.Empty;

        public string ProjectCompletionDate { get; set; } = string.Empty;

        public double? RemainingDays { get; set; }

        public string ReportDate { get; set; } = string.Empty;
    }
}
