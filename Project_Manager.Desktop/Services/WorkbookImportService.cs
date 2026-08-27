using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Repositories;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Services
{
    /// <summary>
    /// Coordinates duplicate checking, parsing, and transactional persistence.
    /// </summary>
    public sealed class WorkbookImportService
    {
        private readonly DailyReportParser _parser;
        private readonly ImportedSheetRepository
            _importedSheetRepository;
        private readonly DailyReportRepository
            _dailyReportRepository;

        public WorkbookImportService(
            DailyReportParser parser,
            ImportedSheetRepository importedSheetRepository,
            DailyReportRepository dailyReportRepository)
        {
            _parser = parser
                ?? throw new ArgumentNullException(
                    nameof(parser));

            _importedSheetRepository =
                importedSheetRepository
                ?? throw new ArgumentNullException(
                    nameof(importedSheetRepository));

            _dailyReportRepository =
                dailyReportRepository
                ?? throw new ArgumentNullException(
                    nameof(dailyReportRepository));
        }

        public Task<WorkbookImportResult>
            ImportWorkbookAsync(
                string filePath,
                string projectId,
                IProgress<string>? progress = null,
                CancellationToken cancellationToken = default)
        {
            return Task.Run(
                () => ImportWorkbook(
                    filePath,
                    projectId,
                    progress,
                    cancellationToken),
                cancellationToken);
        }

        private WorkbookImportResult ImportWorkbook(
            string filePath,
            string projectId,
            IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    "The selected workbook does not exist.",
                    filePath);
            }

            HashSet<string> importedNames =
                _importedSheetRepository
                    .GetImportedSheetNames(projectId);

            progress?.Report(
                $"Previously imported sheets: " +
                $"{importedNames.Count}");

            string fileHash =
                CalculateSha256(filePath);

            string batchId =
                _dailyReportRepository
                    .CreateImportBatch(
                        projectId,
                        filePath,
                        fileHash);

            IReadOnlyList<SheetParseResult>
                parseResults;

            try
            {
                parseResults =
                    _parser.ParseMissingSheets(
                        filePath,
                        importedNames,
                        message => progress?.Report(message));
            }
            catch (Exception ex)
            {
                _dailyReportRepository
                    .CompleteImportBatch(
                        batchId,
                        0,
                        importedNames.Count,
                        1,
                        "Failed",
                        ex.Message);

                throw;
            }

            int importedCount = 0;
            int failedCount = 0;
            var errors = new List<string>();

            foreach (SheetParseResult result
                     in parseResults)
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

                if (!result.Success ||
                    result.Report is null)
                {
                    failedCount++;

                    string error =
                        $"{result.SheetName}: " +
                        $"{result.ParseError ?? "Unknown parsing error."}";

                    errors.Add(error);
                    progress?.Report(
                        $"    NOT SAVED: {error}");

                    continue;
                }

                try
                {
                    _dailyReportRepository.SaveReport(
                        result.Report,
                        projectId,
                        batchId);

                    importedCount++;

                    progress?.Report(
                        $"    SAVED: {result.SheetName}");
                }
                catch (Exception ex)
                {
                    failedCount++;

                    string error =
                        $"{result.SheetName}: {ex.Message}";

                    errors.Add(error);

                    progress?.Report(
                        $"    SAVE FAILED: {error}");
                }
            }

            int skippedCount =
                importedNames.Count;

            string status =
                failedCount == 0
                    ? "Success"
                    : importedCount > 0
                        ? "Partial"
                        : "Failed";

            string? message =
                errors.Count == 0
                    ? null
                    : string.Join(
                        Environment.NewLine,
                        errors);

            _dailyReportRepository
                .CompleteImportBatch(
                    batchId,
                    importedCount,
                    skippedCount,
                    failedCount,
                    status,
                    message);

            return new WorkbookImportResult
            {
                ImportBatchId = batchId,
                ImportedCount = importedCount,
                SkippedCount = skippedCount,
                FailedCount = failedCount,
                Status = status,
                Errors = errors
            };
        }

        private static string CalculateSha256(
            string filePath)
        {
            using var stream =
                File.OpenRead(filePath);

            byte[] hash =
                SHA256.HashData(stream);

            return Convert.ToHexString(hash);
        }
    }
}
