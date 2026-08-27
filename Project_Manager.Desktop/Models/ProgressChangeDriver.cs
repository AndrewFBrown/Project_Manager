using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class ProgressChangeDriver
    {
        public string Area { get; set; } =
            string.Empty;

        public string Activity { get; set; } =
            string.Empty;

        public string TargetLocation { get; set; } =
            string.Empty;

        public double PreviousPlanned { get; set; }

        public double CurrentPlanned { get; set; }

        public double PlannedChange =>
            CurrentPlanned - PreviousPlanned;

        public double PreviousActual { get; set; }

        public double CurrentActual { get; set; }

        public double ActualChange =>
            CurrentActual - PreviousActual;

        public bool IsNewScope =>
            PreviousPlanned <= 0 &&
            CurrentPlanned > 0;

        public bool IsRemovedScope =>
            PreviousPlanned > 0 &&
            CurrentPlanned <= 0;

        public bool IsExpandedScope =>
            PreviousPlanned > 0 &&
            PlannedChange > 0;

        public bool IsReducedScope =>
            CurrentPlanned > 0 &&
            PlannedChange < 0;
    }
}