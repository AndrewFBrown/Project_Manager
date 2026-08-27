using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class ProgressChange
    {
        public string Area { get; set; } = string.Empty;

        public string Activity { get; set; } = string.Empty;

        public double? StartingActual { get; set; }

        public double? EndingActual { get; set; }

        public double Change { get; set; }

        public double? EndingCompletionPercent { get; set; }
    }
}