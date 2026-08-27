namespace Project_Manager.Desktop.Models
{
    public sealed class DailyReportSummary
    {
        public string Id { get; set; } = string.Empty;

        public string ReportDate { get; set; } = string.Empty;

        public string ReportNo { get; set; } = string.Empty;

        public double? TotalPersonnel { get; set; }

        public double? TotalEquipmentNos { get; set; }

        public string SheetName { get; set; } = string.Empty;
    }
}