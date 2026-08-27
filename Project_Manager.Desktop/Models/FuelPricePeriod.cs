using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class FuelPricePeriod
    {
        public string Id { get; set; } =
            string.Empty;

        public string FuelType { get; set; } =
            string.Empty;

        public double PricePerLitre { get; set; }

        public string Currency { get; set; } =
            "SGD";

        public DateTime ValidFrom { get; set; }

        public DateTime ValidTo { get; set; }

        public string Remarks { get; set; } =
            string.Empty;
    }
}