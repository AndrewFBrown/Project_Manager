namespace Project_Manager.Desktop.Models
{
    public sealed class LatestReportInfo
    {
        public bool Found { get; set; }

        public string ReportDate { get; set; } =
            string.Empty;

        public string ReportNumber { get; set; } =
            string.Empty;
    }
}