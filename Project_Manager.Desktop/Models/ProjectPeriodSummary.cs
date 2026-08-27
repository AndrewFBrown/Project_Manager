namespace Project_Manager.Desktop.Models
{
    public sealed class ProjectPeriodSummary
    {
        public string StartDate { get; set; } =
            string.Empty;

        public string EndDate { get; set; } =
            string.Empty;

        public int ReportCount { get; set; }

        public double? StartingProgress
        {
            get;
            set;
        }

        public double? EndingProgress
        {
            get;
            set;
        }

        public double? ProgressChange
        {
            get;
            set;
        }

        public double TotalFuelUsage
        {
            get;
            set;
        }

        public double TotalFuelCost
        {
            get;
            set;
        }

        public double AveragePersonnel
        {
            get;
            set;
        }

        public double MaximumPersonnel
        {
            get;
            set;
        }

        public double MinimumPersonnel
        {
            get;
            set;
        }

        public double Revenue
        {
            get;
            set;
        }

        public double BudgetCost
        {
            get;
            set;
        }

        public double Margin
        {
            get;
            set;
        }

        public int MissingRateCount
        {
            get;
            set;
        }

        public int MissingFuelMappings
        {
            get;
            set;
        }

        public int MissingFuelPrices
        {
            get;
            set;
        }
    }
}