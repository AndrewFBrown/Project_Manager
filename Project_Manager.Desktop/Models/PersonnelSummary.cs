using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class PersonnelSummary
    {
        public string StartDate { get; set; } =
            string.Empty;

        public string EndDate { get; set; } =
            string.Empty;

        public int ReportCount { get; set; }

        public double AveragePersonnel { get; set; }

        public double MaximumPersonnel { get; set; }

        public double MinimumPersonnel { get; set; }
    }
}