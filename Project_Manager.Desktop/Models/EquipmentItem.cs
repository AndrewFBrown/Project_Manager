using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public class EquipmentItem
    {
        public string Equipment { get; set; } = string.Empty;

        public string Capacity { get; set; } = string.Empty;

        public double? Nos { get; set; }

        public double? FuelUsage { get; set; }

        public string Remarks { get; set; } = string.Empty;
    }
}