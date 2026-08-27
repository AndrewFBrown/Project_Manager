using Microsoft.Data.Sqlite;
using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Services;
using System.Collections.Generic;
using System;
using System.IO;

namespace Project_Manager.Desktop.Repositories
{
    /// <summary>
    /// Writes import batches and complete parsed daily reports to SQLite.
    /// Every worksheet is saved in one transaction.
    /// </summary>
    public sealed class DailyReportRepository
    {
        private readonly DatabaseService _databaseService;

        public DailyReportRepository(
            DatabaseService databaseService)
        {
            _databaseService = databaseService
                ?? throw new ArgumentNullException(
                    nameof(databaseService));
        }

        public string CreateImportBatch(
            string projectId,
            string sourceFilePath,
            string? fileHash)
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException(
                    "Project ID cannot be empty.",
                    nameof(projectId));
            }

            if (string.IsNullOrWhiteSpace(sourceFilePath))
            {
                throw new ArgumentException(
                    "Source file path cannot be empty.",
                    nameof(sourceFilePath));
            }

            string batchId =
                Guid.NewGuid().ToString();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText =
                """
                INSERT INTO ImportBatches
                (
                    Id,
                    ProjectId,
                    SourceFileName,
                    SourceFilePath,
                    FileHash,
                    StartedAt,
                    Status,
                    ImportedCount,
                    SkippedCount,
                    FailedCount
                )
                VALUES
                (
                    $id,
                    $projectId,
                    $sourceFileName,
                    $sourceFilePath,
                    $fileHash,
                    $startedAt,
                    'Processing',
                    0,
                    0,
                    0
                );
                """;

            command.Parameters.AddWithValue(
                "$id",
                batchId);

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$sourceFileName",
                Path.GetFileName(sourceFilePath));

            command.Parameters.AddWithValue(
                "$sourceFilePath",
                sourceFilePath);

            command.Parameters.AddWithValue(
                "$fileHash",
                DbValue(fileHash));

            command.Parameters.AddWithValue(
                "$startedAt",
                DateTime.UtcNow.ToString("O"));

            command.ExecuteNonQuery();

            return batchId;
        }

        public void SaveReport(
            ParsedDailyReport report,
            string projectId,
            string importBatchId)
        {
            ArgumentNullException.ThrowIfNull(report);

            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException(
                    "Project ID cannot be empty.",
                    nameof(projectId));
            }

            if (string.IsNullOrWhiteSpace(importBatchId))
            {
                throw new ArgumentException(
                    "Import batch ID cannot be empty.",
                    nameof(importBatchId));
            }

            string importedSheetId =
                Guid.NewGuid().ToString();

            string dailyReportId =
                Guid.NewGuid().ToString();

            string importedAt =
                DateTime.UtcNow.ToString("O");

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var transaction =
                connection.BeginTransaction();

            try
            {
                InsertImportedSheet(
                    connection,
                    transaction,
                    importedSheetId,
                    importBatchId,
                    projectId,
                    report,
                    importedAt);

                InsertDailyReport(
                    connection,
                    transaction,
                    dailyReportId,
                    importedSheetId,
                    projectId,
                    report,
                    importedAt);

                InsertProgressRecords(
                    connection,
                    transaction,
                    dailyReportId,
                    report);

                InsertEquipmentRecords(
                    connection,
                    transaction,
                    dailyReportId,
                    report);

                InsertPersonnelRecords(
                    connection,
                    transaction,
                    dailyReportId,
                    report);

                InsertActivityRecords(
                    connection,
                    transaction,
                    dailyReportId,
                    report);

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public void CompleteImportBatch(
            string importBatchId,
            int importedCount,
            int skippedCount,
            int failedCount,
            string status,
            string? message)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText =
                """
                UPDATE ImportBatches
                SET
                    CompletedAt = $completedAt,
                    Status = $status,
                    ImportedCount = $importedCount,
                    SkippedCount = $skippedCount,
                    FailedCount = $failedCount,
                    Message = $message
                WHERE Id = $id;
                """;

            command.Parameters.AddWithValue(
                "$completedAt",
                DateTime.UtcNow.ToString("O"));

            command.Parameters.AddWithValue(
                "$status",
                status);

            command.Parameters.AddWithValue(
                "$importedCount",
                importedCount);

            command.Parameters.AddWithValue(
                "$skippedCount",
                skippedCount);

            command.Parameters.AddWithValue(
                "$failedCount",
                failedCount);

            command.Parameters.AddWithValue(
                "$message",
                DbValue(message));

            command.Parameters.AddWithValue(
                "$id",
                importBatchId);

            command.ExecuteNonQuery();
        }

        public int GetDailyReportCount(
            string projectId)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText =
                """
                SELECT COUNT(*)
                FROM DailyReports
                WHERE ProjectId = $projectId;
                """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            return Convert.ToInt32(
                command.ExecuteScalar());
        }

        private static void InsertImportedSheet(
            SqliteConnection connection,
            SqliteTransaction transaction,
            string importedSheetId,
            string importBatchId,
            string projectId,
            ParsedDailyReport report,
            string importedAt)
        {
            using var command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText =
                """
                INSERT INTO ImportedSheets
                (
                    Id,
                    ImportBatchId,
                    ProjectId,
                    SheetName,
                    ReportDate,
                    ParserVersion,
                    ImportedAt,
                    Status,
                    Message
                )
                VALUES
                (
                    $id,
                    $importBatchId,
                    $projectId,
                    $sheetName,
                    $reportDate,
                    $parserVersion,
                    $importedAt,
                    'Imported',
                    NULL
                );
                """;

            command.Parameters.AddWithValue(
                "$id",
                importedSheetId);

            command.Parameters.AddWithValue(
                "$importBatchId",
                importBatchId);

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$sheetName",
                report.SheetName);

            command.Parameters.AddWithValue(
                "$reportDate",
                DbValue(report.Header.ReportDate));

            command.Parameters.AddWithValue(
                "$parserVersion",
                DailyReportParser.ParserVersion);

            command.Parameters.AddWithValue(
                "$importedAt",
                importedAt);

            command.ExecuteNonQuery();
        }

        private static void InsertDailyReport(
            SqliteConnection connection,
            SqliteTransaction transaction,
            string dailyReportId,
            string importedSheetId,
            string projectId,
            ParsedDailyReport report,
            string createdAt)
        {
            using var command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText =
                """
                INSERT INTO DailyReports
                (
                    Id,
                    ProjectId,
                    ImportedSheetId,
                    SheetName,
                    ReportNo,
                    ProjectStartDate,
                    ProjectCompletionDate,
                    RemainingDays,
                    ReportDate,
                    TotalEquipmentNos,
                    TotalEquipmentVolume,
                    TotalPersonnel,
                    CreatedAt
                )
                VALUES
                (
                    $id,
                    $projectId,
                    $importedSheetId,
                    $sheetName,
                    $reportNo,
                    $projectStartDate,
                    $projectCompletionDate,
                    $remainingDays,
                    $reportDate,
                    $totalEquipmentNos,
                    $totalEquipmentVolume,
                    $totalPersonnel,
                    $createdAt
                );
                """;

            command.Parameters.AddWithValue(
                "$id",
                dailyReportId);

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$importedSheetId",
                importedSheetId);

            command.Parameters.AddWithValue(
                "$sheetName",
                report.SheetName);

            command.Parameters.AddWithValue(
                "$reportNo",
                DbValue(report.Header.ReportNo));

            command.Parameters.AddWithValue(
                "$projectStartDate",
                DbValue(report.Header.ProjectStartDate));

            command.Parameters.AddWithValue(
                "$projectCompletionDate",
                DbValue(report.Header.ProjectCompletionDate));

            command.Parameters.AddWithValue(
                "$remainingDays",
                DbValue(report.Header.RemainingDays));

            command.Parameters.AddWithValue(
                "$reportDate",
                DbValue(report.Header.ReportDate));

            command.Parameters.AddWithValue(
                "$totalEquipmentNos",
                DbValue(report.Totals.TotalEquipmentNos));

            command.Parameters.AddWithValue(
                "$totalEquipmentVolume",
                DbValue(report.Totals.TotalEquipmentVolume));

            command.Parameters.AddWithValue(
                "$totalPersonnel",
                DbValue(report.Totals.TotalPersonnel));

            command.Parameters.AddWithValue(
                "$createdAt",
                createdAt);

            command.ExecuteNonQuery();
        }

        private static void InsertProgressRecords(
            SqliteConnection connection,
            SqliteTransaction transaction,
            string dailyReportId,
            ParsedDailyReport report)
        {
            for (int index = 0;
                 index < report.ProgressItems.Count;
                 index++)
            {
                ProgressItem item =
                    report.ProgressItems[index];

                using var command =
                    connection.CreateCommand();

                command.Transaction = transaction;

                command.CommandText =
                    """
                    INSERT INTO ProgressRecords
                    (
                        Id,
                        DailyReportId,
                        Area,
                        Activity,
                        TargetLocation,
                        TargetVolume,
                        AchievedLocation,
                        AchievedVolume,
                        DailyProgress,
                        CumulativeLocation,
                        PlannedTotal,
                        ActualTotal,
                        RawCompletionPercent,
                        CompletionPercent,
                        SequenceNumber
                    )
                    VALUES
                    (
                        $id,
                        $dailyReportId,
                        $area,
                        $activity,
                        $targetLocation,
                        $targetVolume,
                        $achievedLocation,
                        $achievedVolume,
                        $dailyProgress,
                        $cumulativeLocation,
                        $plannedTotal,
                        $actualTotal,
                        $rawCompletionPercent,
                        $completionPercent,
                        $sequenceNumber
                    );
                    """;

                command.Parameters.AddWithValue(
                    "$id",
                    Guid.NewGuid().ToString());

                command.Parameters.AddWithValue(
                    "$dailyReportId",
                    dailyReportId);

                command.Parameters.AddWithValue(
                    "$area",
                    DbValue(item.Area));

                command.Parameters.AddWithValue(
                    "$activity",
                    item.Activity);

                command.Parameters.AddWithValue(
                    "$targetLocation",
                    DBNull.Value);

                command.Parameters.AddWithValue(
                    "$targetVolume",
                    DbValue(item.TargetVolume));

                command.Parameters.AddWithValue(
                    "$achievedLocation",
                    DbValue(item.AchievedLocation));

                command.Parameters.AddWithValue(
                    "$achievedVolume",
                    DbValue(item.AchievedVolume));

                command.Parameters.AddWithValue(
                    "$dailyProgress",
                    DbValue(item.DailyProgress));

                command.Parameters.AddWithValue(
                    "$cumulativeLocation",
                    DbValue(item.CumulativeLocation));

                command.Parameters.AddWithValue(
                    "$plannedTotal",
                    DbValue(item.PlannedTotal));

                command.Parameters.AddWithValue(
                    "$actualTotal",
                    DbValue(item.ActualTotal));

                command.Parameters.AddWithValue(
                    "$rawCompletionPercent",
                    DbValue(item.RawCompletionPercent));

                command.Parameters.AddWithValue(
                    "$completionPercent",
                    DbValue(item.CompletionPercent));

                command.Parameters.AddWithValue(
                    "$sequenceNumber",
                    index + 1);

                command.ExecuteNonQuery();
            }
        }

        private static void InsertEquipmentRecords(
            SqliteConnection connection,
            SqliteTransaction transaction,
            string dailyReportId,
            ParsedDailyReport report)
        {
            for (int index = 0;
                 index < report.Equipment.Count;
                 index++)
            {
                EquipmentItem item =
                    report.Equipment[index];

                using var command =
                    connection.CreateCommand();

                command.Transaction = transaction;

                command.CommandText =
                    """
                    INSERT INTO EquipmentRecords
                    (
                        Id,
                        DailyReportId,
                        Equipment,
                        Capacity,
                        Nos,
                        Volume,
                        Remarks,
                        SequenceNumber
                    )
                    VALUES
                    (
                        $id,
                        $dailyReportId,
                        $equipment,
                        $capacity,
                        $nos,
                        $volume,
                        $remarks,
                        $sequenceNumber
                    );
                    """;

                command.Parameters.AddWithValue(
                    "$id",
                    Guid.NewGuid().ToString());

                command.Parameters.AddWithValue(
                    "$dailyReportId",
                    dailyReportId);

                command.Parameters.AddWithValue(
                    "$equipment",
                    item.Equipment);

                command.Parameters.AddWithValue(
                    "$capacity",
                    DbValue(item.Capacity));

                command.Parameters.AddWithValue(
                    "$nos",
                    DbValue(item.Nos));

                command.Parameters.AddWithValue(
                    "$volume",
                    DbValue(item.FuelUsage));

                command.Parameters.AddWithValue(
                    "$remarks",
                    DbValue(item.Remarks));

                command.Parameters.AddWithValue(
                    "$sequenceNumber",
                    index + 1);

                command.ExecuteNonQuery();
            }
        }

        private static void InsertPersonnelRecords(
            SqliteConnection connection,
            SqliteTransaction transaction,
            string dailyReportId,
            ParsedDailyReport report)
        {
            for (int index = 0;
                 index < report.Personnel.Count;
                 index++)
            {
                PersonnelItem item =
                    report.Personnel[index];

                using var command =
                    connection.CreateCommand();

                command.Transaction = transaction;

                command.CommandText =
                    """
                    INSERT INTO PersonnelRecords
                    (
                        Id,
                        DailyReportId,
                        Role,
                        Name,
                        Person,
                        Remarks,
                        SequenceNumber
                    )
                    VALUES
                    (
                        $id,
                        $dailyReportId,
                        $role,
                        $name,
                        $person,
                        $remarks,
                        $sequenceNumber
                    );
                    """;

                command.Parameters.AddWithValue(
                    "$id",
                    Guid.NewGuid().ToString());

                command.Parameters.AddWithValue(
                    "$dailyReportId",
                    dailyReportId);

                command.Parameters.AddWithValue(
                    "$role",
                    item.Role);

                command.Parameters.AddWithValue(
                    "$name",
                    DbValue(item.Name));

                command.Parameters.AddWithValue(
                    "$person",
                    DbValue(item.Person));

                command.Parameters.AddWithValue(
                    "$remarks",
                    DbValue(item.Remarks));

                command.Parameters.AddWithValue(
                    "$sequenceNumber",
                    index + 1);

                command.ExecuteNonQuery();
            }
        }

        private static void InsertActivityRecords(
            SqliteConnection connection,
            SqliteTransaction transaction,
            string dailyReportId,
            ParsedDailyReport report)
        {
            for (int index = 0;
                 index < report.Activities.Count;
                 index++)
            {
                ActivityItem item =
                    report.Activities[index];

                using var command =
                    connection.CreateCommand();

                command.Transaction = transaction;

                command.CommandText =
                    """
                    INSERT INTO ActivityRecords
                    (
                        Id,
                        DailyReportId,
                        ActivityDescription,
                        Location,
                        SequenceNumber
                    )
                    VALUES
                    (
                        $id,
                        $dailyReportId,
                        $activityDescription,
                        $location,
                        $sequenceNumber
                    );
                    """;

                command.Parameters.AddWithValue(
                    "$id",
                    Guid.NewGuid().ToString());

                command.Parameters.AddWithValue(
                    "$dailyReportId",
                    dailyReportId);

                command.Parameters.AddWithValue(
                    "$activityDescription",
                    item.ActivityDescription);

                command.Parameters.AddWithValue(
                    "$location",
                    DbValue(item.Location));

                command.Parameters.AddWithValue(
                    "$sequenceNumber",
                    index + 1);

                command.ExecuteNonQuery();
            }
        }

        private static object DbValue(
            string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? DBNull.Value
                : value;
        }

        private static object DbValue(
            double? value)
        {
            return value.HasValue
                ? value.Value
                : DBNull.Value;
        }

        public List<DailyReportSummary> GetReportSummaries(
            string projectId)
        {
            var reports = new List<DailyReportSummary>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            Id,
            SheetName,
            ReportNo,
            ReportDate,
            TotalEquipmentNos,
            TotalPersonnel
        FROM DailyReports
        WHERE ProjectId = $projectId
        ORDER BY ReportDate DESC, SheetName DESC;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                reports.Add(
                    new DailyReportSummary
                    {
                        Id = reader.GetString(0),

                        SheetName = reader.IsDBNull(1)
                            ? string.Empty
                            : reader.GetString(1),

                        ReportNo = reader.IsDBNull(2)
                            ? string.Empty
                            : reader.GetString(2),

                        ReportDate = reader.IsDBNull(3)
                            ? string.Empty
                            : reader.GetString(3),

                        TotalEquipmentNos = reader.IsDBNull(4)
                            ? null
                            : reader.GetDouble(4),

                        TotalPersonnel = reader.IsDBNull(5)
                            ? null
                            : reader.GetDouble(5)
                    });
            }

            return reports;
        }

        public List<ProgressItem> GetProgressRecords(
    string dailyReportId)
        {
            var records = new List<ProgressItem>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            Area,
            Activity,
            TargetLocation,
            TargetVolume,
            AchievedLocation,
            AchievedVolume,
            DailyProgress,
            CumulativeLocation,
            PlannedTotal,
            ActualTotal,
            RawCompletionPercent,
            CompletionPercent
        FROM ProgressRecords
        WHERE DailyReportId = $dailyReportId
        ORDER BY SequenceNumber;
        """;

            command.Parameters.AddWithValue(
                "$dailyReportId",
                dailyReportId);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                records.Add(new ProgressItem
                {
                    Area = ReadString(reader, 0),
                    Activity = ReadString(reader, 1),
                    TargetLocation = ReadString(reader, 2),
                    TargetVolume = ReadDouble(reader, 3),
                    AchievedLocation = ReadString(reader, 4),
                    AchievedVolume = ReadDouble(reader, 5),
                    DailyProgress = ReadDouble(reader, 6),
                    CumulativeLocation = ReadString(reader, 7),
                    PlannedTotal = ReadDouble(reader, 8),
                    ActualTotal = ReadDouble(reader, 9),
                    RawCompletionPercent = ReadString(reader, 10),
                    CompletionPercent = ReadDouble(reader, 11)
                });
            }

            return records;
        }

        public List<EquipmentItem> GetEquipmentRecords(
            string dailyReportId)
        {
            var records = new List<EquipmentItem>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            Equipment,
            Capacity,
            Nos,
            Volume,
            Remarks
        FROM EquipmentRecords
        WHERE DailyReportId = $dailyReportId
        ORDER BY SequenceNumber;
        """;

            command.Parameters.AddWithValue(
                "$dailyReportId",
                dailyReportId);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                records.Add(new EquipmentItem
                {
                    Equipment = ReadString(reader, 0),
                    Capacity = ReadString(reader, 1),
                    Nos = ReadDouble(reader, 2),
                    FuelUsage = ReadDouble(reader, 3),
                    Remarks = ReadString(reader, 4)
                });
            }

            return records;
        }

        public List<PersonnelItem> GetPersonnelRecords(
            string dailyReportId)
        {
            var records = new List<PersonnelItem>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            Role,
            Name,
            Person,
            Remarks
        FROM PersonnelRecords
        WHERE DailyReportId = $dailyReportId
        ORDER BY SequenceNumber;
        """;

            command.Parameters.AddWithValue(
                "$dailyReportId",
                dailyReportId);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                records.Add(new PersonnelItem
                {
                    Role = ReadString(reader, 0),
                    Name = ReadString(reader, 1),
                    Person = ReadDouble(reader, 2),
                    Remarks = ReadString(reader, 3)
                });
            }

            return records;
        }

        public List<ActivityItem> GetActivityRecords(
            string dailyReportId)
        {
            var records = new List<ActivityItem>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            ActivityDescription,
            Location
        FROM ActivityRecords
        WHERE DailyReportId = $dailyReportId
        ORDER BY SequenceNumber;
        """;

            command.Parameters.AddWithValue(
                "$dailyReportId",
                dailyReportId);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                records.Add(new ActivityItem
                {
                    ActivityDescription =
                        ReadString(reader, 0),

                    Location =
                        ReadString(reader, 1)
                });
            }

            return records;
        }

        private static string ReadString(
    Microsoft.Data.Sqlite.SqliteDataReader reader,
    int columnIndex)
        {
            return reader.IsDBNull(columnIndex)
                ? string.Empty
                : reader.GetString(columnIndex);
        }

        private static double? ReadDouble(
            Microsoft.Data.Sqlite.SqliteDataReader reader,
            int columnIndex)
        {
            return reader.IsDBNull(columnIndex)
                ? null
                : reader.GetDouble(columnIndex);
        }

        public List<FuelUsageSummary> GetFuelUsageSummary(
    string projectId,
    string startDate,
    string endDate)
        {
            var results = new List<FuelUsageSummary>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            e.Equipment,
            SUM(COALESCE(e.Volume, 0)),
            COUNT(
                DISTINCT CASE
                    WHEN COALESCE(e.Volume, 0) > 0
                    THEN d.ReportDate
                END
            )
        FROM EquipmentRecords e
        INNER JOIN DailyReports d
            ON d.Id = e.DailyReportId
        WHERE d.ProjectId = $projectId
          AND d.ReportDate >= $startDate
          AND d.ReportDate <= $endDate
        GROUP BY e.Equipment
        HAVING SUM(COALESCE(e.Volume, 0)) > 0
        ORDER BY SUM(COALESCE(e.Volume, 0)) DESC;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$startDate",
                startDate);

            command.Parameters.AddWithValue(
                "$endDate",
                endDate);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                results.Add(new FuelUsageSummary
                {
                    Equipment = reader.IsDBNull(0)
                        ? string.Empty
                        : reader.GetString(0),

                    TotalFuelUsage = reader.IsDBNull(1)
                        ? 0
                        : reader.GetDouble(1),

                    RecordedDays = reader.IsDBNull(2)
                        ? 0
                        : reader.GetInt32(2)
                });
            }

            return results;
        }

        public PersonnelPeriodStatistics GetPersonnelPeriodStatistics(
    string projectId,
    string startDate,
    string endDate)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            COUNT(*),
            AVG(TotalPersonnel),
            MAX(TotalPersonnel),
            MIN(TotalPersonnel)
        FROM DailyReports
        WHERE ProjectId = $projectId
          AND ReportDate >= $startDate
          AND ReportDate <= $endDate;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$startDate",
                startDate);

            command.Parameters.AddWithValue(
                "$endDate",
                endDate);

            using var reader =
                command.ExecuteReader();

            if (!reader.Read())
            {
                return new PersonnelPeriodStatistics();
            }

            return new PersonnelPeriodStatistics
            {
                ReportCount = reader.IsDBNull(0)
                    ? 0
                    : Convert.ToInt32(reader.GetInt64(0)),

                AveragePersonnel = reader.IsDBNull(1)
                    ? 0
                    : reader.GetDouble(1),

                MaximumPersonnel = reader.IsDBNull(2)
                    ? 0
                    : reader.GetDouble(2),

                MinimumPersonnel = reader.IsDBNull(3)
                    ? 0
                    : reader.GetDouble(3)
            };
        }

        public DateTime? GetEarliestReportDate(
    string projectId)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT MIN(ReportDate)
        FROM DailyReports
        WHERE ProjectId = $projectId;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            object? result =
                command.ExecuteScalar();

            if (result is null ||
                result == DBNull.Value)
            {
                return null;
            }

            return DateTime.TryParse(
                result.ToString(),
                out DateTime date)
                    ? date
                    : null;
        }

        public LatestReportInfo GetLatestReport(
    string projectId)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            ReportDate,
            COALESCE(ReportNo, '')
        FROM DailyReports
        WHERE ProjectId = $projectId
        ORDER BY ReportDate DESC
        LIMIT 1;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            using var reader =
                command.ExecuteReader();

            if (!reader.Read())
            {
                return new LatestReportInfo
                {
                    Found = false
                };
            }

            return new LatestReportInfo
            {
                Found = true,

                ReportDate =
                    reader.IsDBNull(0)
                        ? string.Empty
                        : reader.GetString(0),

                ReportNumber =
                    reader.IsDBNull(1)
                        ? string.Empty
                        : reader.GetString(1)
            };
        }

        public AvailableReportRange GetAvailableReportRange(
    string projectId)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            MIN(ReportDate),
            MAX(ReportDate),
            COUNT(*)
        FROM DailyReports
        WHERE ProjectId = $projectId;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            using var reader =
                command.ExecuteReader();

            if (!reader.Read())
            {
                return new AvailableReportRange
                {
                    Found = false
                };
            }

            int reportCount =
                reader.IsDBNull(2)
                    ? 0
                    : Convert.ToInt32(
                        reader.GetValue(2));

            if (reportCount <= 0)
            {
                return new AvailableReportRange
                {
                    Found = false
                };
            }

            return new AvailableReportRange
            {
                Found = true,

                EarliestDate =
                    reader.IsDBNull(0)
                        ? string.Empty
                        : reader.GetString(0),

                LatestDate =
                    reader.IsDBNull(1)
                        ? string.Empty
                        : reader.GetString(1),

                ReportCount =
                    reportCount
            };
        }
    }
}
