using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class FuelUsageSummary
    {
        public string Equipment { get; set; } = string.Empty;

        public double TotalFuelUsage { get; set; }

        public int RecordedDays { get; set; }
    }
}