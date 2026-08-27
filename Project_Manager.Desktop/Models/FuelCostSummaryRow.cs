using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class FuelCostSummaryRow
    {
        public string EquipmentName { get; set; } =
            string.Empty;

        public string FuelType { get; set; } =
            string.Empty;

        public double TotalFuelUsage { get; set; }

        public double PricedFuelUsage { get; set; }

        public double? AveragePricePerLitre { get; set; }

        public double TotalFuelCost { get; set; }

        public int MissingMappingRecords { get; set; }

        public int MissingPriceRecords { get; set; }

        public bool IsFullyPriced =>
            MissingMappingRecords == 0 &&
            MissingPriceRecords == 0;
    }
}
