using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class PeriodActivitySummary
    {
        public string ActivityDescription { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public int RecordedDays { get; set; }
    }
}
