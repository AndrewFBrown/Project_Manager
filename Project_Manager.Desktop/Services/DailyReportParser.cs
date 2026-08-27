using ClosedXML.Excel;
using Project_Manager.Desktop.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Project_Manager.Desktop.Services
{
    /// <summary>
    /// Parses the DPR workbook while detecting movable sections from their labels.
    /// This supports older and newer worksheet layouts where the equipment,
    /// personnel, totals, and activities sections appear on different rows.
    /// </summary>
    public sealed class DailyReportParser
    {
        public const string ParserVersion = "2.0-dynamic-sections";

        private const int ProgressStartRow = 12;
        private const int LastRelevantColumn = 32; // AF

        private static readonly Regex WhitespaceRegex =
            new(@"\s+", RegexOptions.Compiled);

        public ParsedDailyReport ParseLatestSheet(string filePath)
        {
            ValidateFilePath(filePath);

            using var workbook = new XLWorkbook(filePath);

            var worksheet = workbook.Worksheets
                .Reverse()
                .FirstOrDefault(IsReportWorksheet)
                ?? throw new InvalidOperationException(
                    "The workbook does not contain a daily report worksheet.");

            return ParseSheet(worksheet);
        }

        public IReadOnlyList<SheetParseResult> ParseAllSheets(
            string filePath,
            Action<string>? progress = null)
        {
            ValidateFilePath(filePath);

            using var workbook = new XLWorkbook(filePath);

            var worksheets = workbook.Worksheets
                .Where(IsReportWorksheet)
                .ToList();

            var results = new List<SheetParseResult>();
            int total = worksheets.Count;

            progress?.Invoke(
                $"Report sheets: {total} " +
                $"(workbook total: {workbook.Worksheets.Count})");

            for (int index = 0; index < total; index++)
            {
                var worksheet = worksheets[index];

                progress?.Invoke(
                    $"[{index + 1}/{total}] Parsing {worksheet.Name}");

                results.Add(ParseSafely(worksheet, progress));
            }

            return results;
        }

        public IReadOnlyList<SheetParseResult> ParseMissingSheets(
            string filePath,
            IEnumerable<string> existingSheets,
            Action<string>? progress = null)
        {
            ValidateFilePath(filePath);

            var existing = new HashSet<string>(
                existingSheets ?? Enumerable.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);

            using var workbook = new XLWorkbook(filePath);

            var reportWorksheets = workbook.Worksheets
                .Where(IsReportWorksheet)
                .ToList();

            var missingWorksheets = reportWorksheets
                .Where(worksheet => !existing.Contains(worksheet.Name))
                .ToList();

            progress?.Invoke($"Report sheets: {reportWorksheets.Count}");
            progress?.Invoke($"New sheets to parse: {missingWorksheets.Count}");
            progress?.Invoke(
                $"Already imported: " +
                $"{reportWorksheets.Count - missingWorksheets.Count}");

            var results = new List<SheetParseResult>();
            int total = missingWorksheets.Count;

            for (int index = 0; index < total; index++)
            {
                var worksheet = missingWorksheets[index];

                progress?.Invoke(
                    $"[{index + 1}/{total}] Parsing {worksheet.Name}");

                results.Add(ParseSafely(worksheet, progress));
            }

            return results;
        }

        public ParsedDailyReport ParseSheet(IXLWorksheet worksheet)
        {
            ArgumentNullException.ThrowIfNull(worksheet);

            if (!IsReportWorksheet(worksheet))
            {
                throw new InvalidOperationException(
                    $"Worksheet '{worksheet.Name}' is a template or " +
                    "is not recognised as a daily report.");
            }

            ReportLayout layout = DetectLayout(worksheet);

            return new ParsedDailyReport
            {
                SheetName = worksheet.Name,
                Header = ParseHeader(worksheet),
                ProgressItems = ParseProgressTable(
                    worksheet,
                    layout.ProgressStartRow,
                    layout.ProgressEndRow),
                Equipment = ParseEquipmentTable(
                    worksheet,
                    layout.ResourceStartRow,
                    layout.ResourceEndRow),
                Personnel = ParsePersonnelTable(
                    worksheet,
                    layout.ResourceStartRow,
                    layout.ResourceEndRow),
                Activities = ParseActivitiesTable(
                    worksheet,
                    layout.ActivitiesStartRow,
                    layout.ActivitiesEndRow),
                Totals = ParseTotals(
                    worksheet,
                    layout.TotalsRow)
            };
        }

        private SheetParseResult ParseSafely(
            IXLWorksheet worksheet,
            Action<string>? progress)
        {
            try
            {
                ParsedDailyReport report = ParseSheet(worksheet);

                progress?.Invoke(
                    $"    OK: {report.ProgressItems.Count} progress, " +
                    $"{report.Equipment.Count} equipment, " +
                    $"{report.Personnel.Count} personnel, " +
                    $"{report.Activities.Count} activities");

                return new SheetParseResult
                {
                    SheetName = worksheet.Name,
                    Report = report
                };
            }
            catch (Exception ex)
            {
                progress?.Invoke(
                    $"    FAILED: {worksheet.Name} - {ex.Message}");

                return new SheetParseResult
                {
                    SheetName = worksheet.Name,
                    ParseError = ex.Message
                };
            }
        }

        private static ReportLayout DetectLayout(
            IXLWorksheet worksheet)
        {
            int vesselsHeaderRow = FindSectionRow(
                worksheet,
                text =>
                    text.Contains(
                        "vessels",
                        StringComparison.OrdinalIgnoreCase) &&
                    text.Contains(
                        "involved",
                        StringComparison.OrdinalIgnoreCase),
                "VI. Vessels Involved");

            int activitiesHeaderRow = FindSectionRow(
                worksheet,
                text =>
                    text.Contains(
                        "viii",
                        StringComparison.OrdinalIgnoreCase) &&
                    text.Contains(
                        "activities",
                        StringComparison.OrdinalIgnoreCase),
                "VIII. Activities");

            int remarksHeaderRow = FindSectionRow(
                worksheet,
                text =>
                    text.Contains(
                        "remarks",
                        StringComparison.OrdinalIgnoreCase) &&
                    text.Contains(
                        "bottle",
                        StringComparison.OrdinalIgnoreCase),
                "Remarks & Bottle necks");

            int progressEndRow = vesselsHeaderRow - 2;
            int resourceStartRow = vesselsHeaderRow + 2;
            int totalsRow = activitiesHeaderRow - 2;
            int resourceEndRow = totalsRow - 1;
            int activitiesStartRow = activitiesHeaderRow + 2;
            int activitiesEndRow = remarksHeaderRow - 1;

            ValidateRange(
                worksheet.Name,
                "progress",
                ProgressStartRow,
                progressEndRow);

            ValidateRange(
                worksheet.Name,
                "equipment/personnel",
                resourceStartRow,
                resourceEndRow);

            ValidateRange(
                worksheet.Name,
                "activities",
                activitiesStartRow,
                activitiesEndRow);

            if (totalsRow <= resourceStartRow)
            {
                throw new InvalidOperationException(
                    $"Worksheet '{worksheet.Name}' has an invalid totals row " +
                    $"({totalsRow}).");
            }

            return new ReportLayout
            {
                ProgressStartRow = ProgressStartRow,
                ProgressEndRow = progressEndRow,
                ResourceStartRow = resourceStartRow,
                ResourceEndRow = resourceEndRow,
                TotalsRow = totalsRow,
                ActivitiesStartRow = activitiesStartRow,
                ActivitiesEndRow = activitiesEndRow
            };
        }

        private static int FindSectionRow(
            IXLWorksheet worksheet,
            Func<string, bool> match,
            string sectionName)
        {
            int lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 100;

            for (int row = 1; row <= lastRow; row++)
            {
                for (int column = 1;
                     column <= LastRelevantColumn;
                     column++)
                {
                    string text = Clean(
                        worksheet.Cell(row, column));

                    if (!string.IsNullOrWhiteSpace(text) &&
                        match(text))
                    {
                        return row;
                    }
                }
            }

            throw new InvalidOperationException(
                $"Worksheet '{worksheet.Name}' does not contain the " +
                $"'{sectionName}' section.");
        }

        private static void ValidateRange(
            string sheetName,
            string sectionName,
            int startRow,
            int endRow)
        {
            if (startRow <= 0 || endRow < startRow)
            {
                throw new InvalidOperationException(
                    $"Worksheet '{sheetName}' has an invalid " +
                    $"{sectionName} range: {startRow}-{endRow}.");
            }
        }

        private static ReportHeader ParseHeader(
            IXLWorksheet worksheet)
        {
            return new ReportHeader
            {
                ReportNo = Clean(worksheet.Cell("B9")),
                ProjectStartDate = Clean(worksheet.Cell("H9")),
                ProjectCompletionDate = Clean(
                    worksheet.Cell("O9")),
                RemainingDays = ToDouble(worksheet.Cell("V9")),
                ReportDate = Clean(worksheet.Cell("AD9"))
            };
        }

        private static List<ProgressItem> ParseProgressTable(
            IXLWorksheet worksheet,
            int startRow,
            int endRow)
        {
            var rows = new List<ProgressItem>();
            string currentArea = string.Empty;

            for (int row = startRow; row <= endRow; row++)
            {
                string area = Clean(
                    worksheet.Cell(row, 1));

                string activity = Clean(
                    worksheet.Cell(row, 4));

                if (!string.IsNullOrWhiteSpace(area))
                {
                    currentArea = area;
                }

                if (string.IsNullOrWhiteSpace(activity))
                {
                    continue;
                }

                double? plannedTotal = ToDouble(
                    worksheet.Cell(row, 23));

                double? actualTotal = ToDouble(
                    worksheet.Cell(row, 25));

                IXLCell rawPercentCell =
                    worksheet.Cell(row, 27);

                double? rawPercent =
                    ToDouble(rawPercentCell);

                rows.Add(new ProgressItem
                {
                    Area = currentArea,
                    Activity = activity,
                    TargetLocation = Clean(
                        worksheet.Cell(row, 8)),
                    TargetVolume = ToDouble(
                        worksheet.Cell(row, 11)),
                    AchievedLocation = Clean(
                        worksheet.Cell(row, 13)),
                    AchievedVolume = ToDouble(
                        worksheet.Cell(row, 16)),
                    DailyProgress = ToDouble(
                        worksheet.Cell(row, 18)),
                    CumulativeLocation = Clean(
                        worksheet.Cell(row, 20)),
                    PlannedTotal = plannedTotal,
                    ActualTotal = actualTotal,
                    RawCompletionPercent = Clean(
                        rawPercentCell),
                    CompletionPercent = ConvertPercent(
                        rawPercent,
                        plannedTotal,
                        actualTotal)
                });
            }

            return rows;
        }

        private static List<EquipmentItem> ParseEquipmentTable(
            IXLWorksheet worksheet,
            int startRow,
            int endRow)
        {
            var rows = new List<EquipmentItem>();

            for (int row = startRow; row <= endRow; row++)
            {
                string equipment = Clean(
                    worksheet.Cell(row, 4));

                if (string.IsNullOrWhiteSpace(equipment))
                {
                    continue;
                }

                rows.Add(new EquipmentItem
                {
                    Equipment = equipment,
                    Capacity = Clean(
                        worksheet.Cell(row, 7)),
                    Nos = ToDouble(
                        worksheet.Cell(row, 10)),
                    FuelUsage = ToDouble(
                        worksheet.Cell(row, 12)),
                    Remarks = Clean(
                        worksheet.Cell(row, 14))
                });
            }

            return rows;
        }

        private static List<PersonnelItem> ParsePersonnelTable(
            IXLWorksheet worksheet,
            int startRow,
            int endRow)
        {
            var rows = new List<PersonnelItem>();

            for (int row = startRow; row <= endRow; row++)
            {
                string role = Clean(
                    worksheet.Cell(row, 20));

                if (string.IsNullOrWhiteSpace(role))
                {
                    continue;
                }

                rows.Add(new PersonnelItem
                {
                    Role = role,
                    Name = Clean(
                        worksheet.Cell(row, 23)),
                    Person = ToDouble(
                        worksheet.Cell(row, 26)),
                    Remarks = Clean(
                        worksheet.Cell(row, 28))
                });
            }

            return rows;
        }

        private static List<ActivityItem> ParseActivitiesTable(
            IXLWorksheet worksheet,
            int startRow,
            int endRow)
        {
            var rows = new List<ActivityItem>();

            for (int row = startRow; row <= endRow; row++)
            {
                string activity = Clean(
                    worksheet.Cell(row, 1));

                if (string.IsNullOrWhiteSpace(activity))
                {
                    continue;
                }

                rows.Add(new ActivityItem
                {
                    ActivityDescription = activity,
                    Location = Clean(
                        worksheet.Cell(row, 6))
                });
            }

            return rows;
        }

        private static ReportTotals ParseTotals(
            IXLWorksheet worksheet,
            int totalsRow)
        {
            return new ReportTotals
            {
                TotalEquipmentNos = ToDouble(
                    worksheet.Cell(totalsRow, 9)),
                TotalEquipmentVolume = ToDouble(
                    worksheet.Cell(totalsRow, 11)),
                TotalPersonnel = ToDouble(
                    worksheet.Cell(totalsRow, 26))
            };
        }

        private static string Clean(IXLCell cell)
        {
            XLCellValue value = GetEffectiveValue(cell);

            if (value.IsBlank)
            {
                return string.Empty;
            }

            if (value.IsDateTime)
            {
                return value
                    .GetDateTime()
                    .ToString(
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture);
            }

            string text = value.ToString()
                .Replace("\r", " ")
                .Replace("\n", " ");

            return WhitespaceRegex
                .Replace(text, " ")
                .Trim();
        }

        private static double? ToDouble(IXLCell cell)
        {
            XLCellValue value = GetEffectiveValue(cell);

            if (value.IsBlank)
            {
                return null;
            }

            if (value.IsNumber)
            {
                return value.GetNumber();
            }

            string text = value
                .ToString()
                .Replace(",", string.Empty)
                .Replace("%", string.Empty)
                .Trim();

            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            if (double.TryParse(
                    text,
                    NumberStyles.Float |
                    NumberStyles.AllowThousands,
                    CultureInfo.InvariantCulture,
                    out double invariantNumber))
            {
                return invariantNumber;
            }

            if (double.TryParse(
                    text,
                    NumberStyles.Float |
                    NumberStyles.AllowThousands,
                    CultureInfo.CurrentCulture,
                    out double currentCultureNumber))
            {
                return currentCultureNumber;
            }

            return null;
        }

        private static XLCellValue GetEffectiveValue(
            IXLCell cell)
        {
            return cell.HasFormula
                ? cell.CachedValue
                : cell.Value;
        }

        private static double? ConvertPercent(
            double? value,
            double? plannedTotal = null,
            double? actualTotal = null)
        {
            if (plannedTotal.HasValue &&
                plannedTotal.Value > 0 &&
                actualTotal.HasValue)
            {
                return Math.Round(
                    actualTotal.Value /
                    plannedTotal.Value * 100,
                    2,
                    MidpointRounding.ToEven);
            }

            if (!value.HasValue)
            {
                return null;
            }

            double number = value.Value;

            if (number >= 0.95 && number <= 1.05)
            {
                return 100.0;
            }

            if (number >= 0 && number < 1)
            {
                return Math.Round(
                    number * 100,
                    2,
                    MidpointRounding.ToEven);
            }

            return Math.Round(
                number,
                2,
                MidpointRounding.ToEven);
        }

        private static bool IsReportWorksheet(
            IXLWorksheet worksheet)
        {
            return !worksheet.Name.Contains(
                "Daily Work Report",
                StringComparison.OrdinalIgnoreCase);
        }

        private static void ValidateFilePath(
            string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException(
                    "The workbook path cannot be empty.",
                    nameof(filePath));
            }

            if (!System.IO.File.Exists(filePath))
            {
                throw new System.IO.FileNotFoundException(
                    "The workbook file does not exist.",
                    filePath);
            }
        }

        private sealed class ReportLayout
        {
            public int ProgressStartRow { get; init; }
            public int ProgressEndRow { get; init; }
            public int ResourceStartRow { get; init; }
            public int ResourceEndRow { get; init; }
            public int TotalsRow { get; init; }
            public int ActivitiesStartRow { get; init; }
            public int ActivitiesEndRow { get; init; }
        }
    }
}