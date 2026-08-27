namespace Project_Manager.Desktop.Models
{
    public sealed class ProjectConversationContext
    {
        public string LastUserQuestion { get; set; } =
            string.Empty;

        public string LastResolvedQuestion { get; set; } =
            string.Empty;

        public string LastAssistantAnswer { get; set; } =
            string.Empty;

        public string LastDomain { get; set; } =
            string.Empty;

        public string LastOperation { get; set; } =
            string.Empty;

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

        public bool HasPendingClarification { get; set; }

        public string PendingClarificationQuestion { get; set; } =
            string.Empty;

        public void Clear()
        {
            LastUserQuestion = string.Empty;
            LastResolvedQuestion = string.Empty;
            LastAssistantAnswer = string.Empty;

            LastDomain = string.Empty;
            LastOperation = string.Empty;

            StartDate = string.Empty;
            EndDate = string.Empty;
            TargetDate = string.Empty;
            SecondStartDate = string.Empty;
            SecondEndDate = string.Empty;

            EquipmentName = string.Empty;
            FuelType = string.Empty;
            Activity = string.Empty;

            HasPendingClarification = false;
            PendingClarificationQuestion = string.Empty;
        }
    }
}