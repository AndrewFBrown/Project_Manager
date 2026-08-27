using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;

namespace Project_Manager.Desktop.Models
{
    public sealed class DailyFuelChartPoint
    {
        public DateTime ReportDate { get; set; }

        public double DieselUsage { get; set; }

        public double MgoUsage { get; set; }

        public double PetrolUsage { get; set; }

        public double TotalUsage { get; set; }

        public double TotalFuelCost { get; set; }

        public int MissingMappingRecords { get; set; }

        public int MissingPriceRecords { get; set; }
    }
}
