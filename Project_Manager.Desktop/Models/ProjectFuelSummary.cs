namespace Project_Manager.Desktop.Models
{
    public sealed class ProjectFuelSummary
    {
        public string StartDate { get; set; } =
            string.Empty;

        public string EndDate { get; set; } =
            string.Empty;

        public string FuelType { get; set; } =
            string.Empty;

        public double TotalUsage { get; set; }

        public double TotalCost { get; set; }

        public string HighestConsumptionEquipment
        {
            get;
            set;
        } = string.Empty;

        public double HighestEquipmentUsage
        {
            get;
            set;
        }

        public int MissingMappingRecords
        {
            get;
            set;
        }

        public int MissingPriceRecords
        {
            get;
            set;
        }
    }
}