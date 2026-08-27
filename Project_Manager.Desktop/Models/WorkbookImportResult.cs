using System.Collections.Generic;

namespace Project_Manager.Desktop.Models
{
    public sealed class WorkbookImportResult
    {
        public string? ImportBatchId { get; init; }

        public int ImportedCount { get; init; }

        public int SkippedCount { get; init; }

        public int FailedCount { get; init; }

        public string Status { get; init; } =
            "Unknown";

        public List<string> Errors { get; init; } =
            new();
    }
}
