using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public class ProgressItem
    {
        public string Area { get; set; } = string.Empty;

        public string Activity { get; set; } = string.Empty;

        public string TargetLocation { get; set; } = string.Empty;

        public double? TargetVolume { get; set; }

        public string AchievedLocation { get; set; } = string.Empty;

        public double? AchievedVolume { get; set; }

        public double? DailyProgress { get; set; }

        public string CumulativeLocation { get; set; } = string.Empty;

        public double? PlannedTotal { get; set; }

        public double? ActualTotal { get; set; }

        public string RawCompletionPercent { get; set; } = string.Empty;

        public double? CompletionPercent { get; set; }
    }
}
