using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public class PersonnelItem
    {
        public string Role { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public double? Person { get; set; }

        public string Remarks { get; set; } = string.Empty;
    }
}
