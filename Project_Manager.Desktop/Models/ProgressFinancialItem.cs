using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class ProgressFinancialItem
    {
        public string WorkItemId { get; set; } = string.Empty;

        public string WorkCode { get; set; } = string.Empty;

        public string Area { get; set; } = string.Empty;

        public string Activity { get; set; } = string.Empty;

        public string TargetLocation { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public double? PlannedQuantity { get; set; }

        public double StartingActual { get; set; }

        public double EndingActual { get; set; }

        public double PeriodQuantity { get; set; }

        public double RevenueRate { get; set; }

        public double BudgetCostRate { get; set; }

        public double PeriodRevenue { get; set; }

        public double PeriodBudgetCost { get; set; }

        public double BudgetedMargin { get; set; }

        public double? CompletionPercent { get; set; }

        public bool HasRate { get; set; }

        public bool HasNegativeChange =>
            PeriodQuantity < 0;
    }
}
