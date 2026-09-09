using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class CurrentDateTimeInfo
    {
        public string LocalDate { get; set; } =
            string.Empty;

        public string LocalTime { get; set; } =
            string.Empty;

        public string DateTimeIso { get; set; } =
            string.Empty;

        public string TimeZone { get; set; } =
            string.Empty;

        public string UtcOffset { get; set; } =
            string.Empty;

        public string DayOfWeek { get; set; } =
            string.Empty;
    }
}