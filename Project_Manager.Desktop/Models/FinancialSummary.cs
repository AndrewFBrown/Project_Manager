using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class FinancialSummary
    {
        public string StartDate { get; set; } =
            string.Empty;

        public string EndDate { get; set; } =
            string.Empty;

        public double Revenue { get; set; }

        public double BudgetCost { get; set; }

        public double Margin { get; set; }

        public double MarginPercent { get; set; }

        public int WorkItemCount { get; set; }

        public int MissingRateCount { get; set; }

        public int NegativeProgressCount { get; set; }

        public string HighestRevenueActivity { get; set; } =
            string.Empty;

        public double HighestActivityRevenue { get; set; }
    }
}