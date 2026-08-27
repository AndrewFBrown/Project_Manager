using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class WorkItemRateRow
    {
        public string Id { get; set; } = string.Empty;

        public string WorkCode { get; set; } = string.Empty;

        public string Area { get; set; } = string.Empty;

        public string Activity { get; set; } = string.Empty;

        public string TargetLocation { get; set; } =
            string.Empty;

        public double? PlannedQuantity { get; set; }

        public string Unit { get; set; } = string.Empty;

        public double RevenueRate { get; set; }

        public double BudgetCostRate { get; set; }

        public string Currency { get; set; } = "SGD";

        public bool HasRate { get; set; }
    }
}