namespace Project_Manager.Desktop.Models
{
    public sealed class ProjectQuestionRoute
    {
        public string TurnType { get; set; } =
            "new_request";

        public string ResolvedQuestion { get; set; } =
            string.Empty;

        public string Domain { get; set; } =
            "unknown";

        public string Operation { get; set; } =
            "unknown";

        public string StartDate { get; set; } =
            string.Empty;

        public string EndDate { get; set; } =
            string.Empty;

        public string TargetDate { get; set; } =
            string.Empty;

        public string SecondStartDate { get; set; } =
            string.Empty;

        public string SecondEndDate { get; set; } =
            string.Empty;

        public string EquipmentName { get; set; } =
            string.Empty;

        public string FuelType { get; set; } =
            string.Empty;

        public string Activity { get; set; } =
            string.Empty;

        public bool NeedsClarification { get; set; }

        public string ClarificationQuestion { get; set; } =
            string.Empty;
    }
}