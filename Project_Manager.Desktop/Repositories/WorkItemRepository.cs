using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Services;
using System.Text.RegularExpressions;

namespace Project_Manager.Desktop.Repositories
{
    public sealed class WorkItemRepository
    {
        private readonly DatabaseService _databaseService;

        public WorkItemRepository(
            DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        public int SyncWorkItemsFromProgress(
    string projectId)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var transaction =
                connection.BeginTransaction();

            try
            {
                var existingWorkItems =
                    new Dictionary<string, string>(
                        StringComparer.OrdinalIgnoreCase);

                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;

                    command.CommandText = """
                SELECT Id, NormalizedKey
                FROM WorkItems
                WHERE ProjectId = $projectId;
                """;

                    command.Parameters.AddWithValue(
                        "$projectId",
                        projectId);

                    using var reader =
                        command.ExecuteReader();

                    while (reader.Read())
                    {
                        existingWorkItems[
                            reader.GetString(1)] =
                            reader.GetString(0);
                    }
                }

                var progressRows = new List<ProgressSourceRow>();

                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;

                    command.CommandText = """
                SELECT
                    p.Id,
                    COALESCE(p.Area, ''),
                    p.Activity,
                    COALESCE(p.TargetLocation, ''),
                    p.PlannedTotal
                FROM ProgressRecords p
                INNER JOIN DailyReports d
                    ON d.Id = p.DailyReportId
                WHERE d.ProjectId = $projectId;
                """;

                    command.Parameters.AddWithValue(
                        "$projectId",
                        projectId);

                    using var reader =
                        command.ExecuteReader();

                    while (reader.Read())
                    {
                        progressRows.Add(
                            new ProgressSourceRow
                            {
                                ProgressRecordId =
                                    reader.GetString(0),

                                Area =
                                    reader.GetString(1),

                                Activity =
                                    reader.GetString(2),

                                TargetLocation =
                                    reader.GetString(3),

                                PlannedQuantity =
                                    reader.IsDBNull(4)
                                        ? null
                                        : reader.GetDouble(4)
                            });
                    }
                }

                int createdCount = 0;

                foreach (ProgressSourceRow row in progressRows)
                {
                    string normalizedKey =
                        CreateNormalizedKey(
                            row.Area,
                            row.Activity);

                    if (!existingWorkItems.TryGetValue(
                            normalizedKey,
                            out string? workItemId))
                    {
                        workItemId =
                            Guid.NewGuid().ToString();

                        using var insertWorkItem =
                            connection.CreateCommand();

                        insertWorkItem.Transaction =
                            transaction;

                        insertWorkItem.CommandText = """
                    INSERT INTO WorkItems
                    (
                        Id,
                        ProjectId,
                        NormalizedKey,
                        Area,
                        Activity,
                        TargetLocation,
                        PlannedQuantity,
                        IsActive,
                        CreatedAt,
                        UpdatedAt
                    )
                    VALUES
                    (
                        $id,
                        $projectId,
                        $normalizedKey,
                        $area,
                        $activity,
                        $targetLocation,
                        $plannedQuantity,
                        1,
                        $createdAt,
                        $updatedAt
                    );
                    """;

                        string now =
                            DateTime.UtcNow.ToString("O");

                        insertWorkItem.Parameters.AddWithValue(
                            "$id",
                            workItemId);

                        insertWorkItem.Parameters.AddWithValue(
                            "$projectId",
                            projectId);

                        insertWorkItem.Parameters.AddWithValue(
                            "$normalizedKey",
                            normalizedKey);

                        insertWorkItem.Parameters.AddWithValue(
                            "$area",
                            row.Area);

                        insertWorkItem.Parameters.AddWithValue(
                            "$activity",
                            row.Activity);

                        insertWorkItem.Parameters.AddWithValue(
                            "$targetLocation",
                            DbValue(row.TargetLocation));

                        insertWorkItem.Parameters.AddWithValue(
                            "$plannedQuantity",
                            DbValue(row.PlannedQuantity));

                        insertWorkItem.Parameters.AddWithValue(
                            "$createdAt",
                            now);

                        insertWorkItem.Parameters.AddWithValue(
                            "$updatedAt",
                            now);

                        insertWorkItem.ExecuteNonQuery();

                        existingWorkItems[normalizedKey] =
                            workItemId;

                        createdCount++;
                    }

                    using var insertMapping =
                        connection.CreateCommand();

                    insertMapping.Transaction =
                        transaction;

                    insertMapping.CommandText = """
                INSERT OR IGNORE INTO ProgressWorkItemMappings
                (
                    ProgressRecordId,
                    WorkItemId,
                    CreatedAt
                )
                VALUES
                (
                    $progressRecordId,
                    $workItemId,
                    $createdAt
                );
                """;

                    insertMapping.Parameters.AddWithValue(
                        "$progressRecordId",
                        row.ProgressRecordId);

                    insertMapping.Parameters.AddWithValue(
                        "$workItemId",
                        workItemId);

                    insertMapping.Parameters.AddWithValue(
                        "$createdAt",
                        DateTime.UtcNow.ToString("O"));

                    insertMapping.ExecuteNonQuery();
                }

                transaction.Commit();

                return createdCount;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private static string CreateNormalizedKey(
    string area,
    string activity)
        {
            return string.Join(
                "|",
                Normalize(area),
                Normalize(activity));
        }

        private static string Normalize(string value)
        {
            string cleaned =
                Regex.Replace(
                    value ?? string.Empty,
                    @"\s+",
                    " ");

            return cleaned
                .Trim()
                .ToUpperInvariant();
        }

        private static object DbValue(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? DBNull.Value
                : value;
        }

        private static object DbValue(double? value)
        {
            return value.HasValue
                ? value.Value
                : DBNull.Value;
        }

        private sealed class ProgressSourceRow
        {
            public string ProgressRecordId { get; set; } =
                string.Empty;

            public string Area { get; set; } =
                string.Empty;

            public string Activity { get; set; } =
                string.Empty;

            public string TargetLocation { get; set; } =
                string.Empty;

            public double? PlannedQuantity { get; set; }
        }

        public List<WorkItemRateRow> GetWorkItems(
    string projectId)
        {
            var results = new List<WorkItemRateRow>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            w.Id AS WorkItemId,
            COALESCE(w.WorkCode, '') AS WorkCode,
            COALESCE(w.Area, '') AS Area,
            COALESCE(w.Activity, '') AS Activity,
            w.PlannedQuantity AS PlannedQuantity,
            COALESCE(w.Unit, '') AS Unit,

            COALESCE(r.RevenueRate, 0)
                AS RevenueRate,

            COALESCE(r.BudgetCostRate, 0)
                AS BudgetCostRate,

            COALESCE(r.Currency, 'SGD')
                AS Currency,

            CASE
                WHEN r.Id IS NULL THEN 0
                ELSE 1
            END AS HasRate

        FROM WorkItems w

        LEFT JOIN WorkItemRates r
            ON r.Id =
            (
                SELECT r2.Id
                FROM WorkItemRates r2
                WHERE r2.WorkItemId = w.Id
                  AND r2.IsActive = 1
                ORDER BY
                    r2.UpdatedAt DESC,
                    r2.CreatedAt DESC
                LIMIT 1
            )

        WHERE w.ProjectId = $projectId
          AND w.IsActive = 1

        ORDER BY
            w.Area,
            w.Activity;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            using var reader =
                command.ExecuteReader();

            int idIndex =
                reader.GetOrdinal("WorkItemId");

            int workCodeIndex =
                reader.GetOrdinal("WorkCode");

            int areaIndex =
                reader.GetOrdinal("Area");

            int activityIndex =
                reader.GetOrdinal("Activity");

            int plannedQuantityIndex =
                reader.GetOrdinal("PlannedQuantity");

            int unitIndex =
                reader.GetOrdinal("Unit");

            int revenueRateIndex =
                reader.GetOrdinal("RevenueRate");

            int budgetRateIndex =
                reader.GetOrdinal("BudgetCostRate");

            int currencyIndex =
                reader.GetOrdinal("Currency");

            int hasRateIndex =
                reader.GetOrdinal("HasRate");

            while (reader.Read())
            {
                results.Add(
                    new WorkItemRateRow
                    {
                        Id =
                            reader.GetString(idIndex),

                        WorkCode =
                            reader.GetString(workCodeIndex),

                        Area =
                            reader.GetString(areaIndex),

                        Activity =
                            reader.GetString(activityIndex),

                        PlannedQuantity =
                            reader.IsDBNull(plannedQuantityIndex)
                                ? null
                                : reader.GetDouble(
                                    plannedQuantityIndex),

                        Unit =
                            reader.GetString(unitIndex),

                        RevenueRate =
                            reader.GetDouble(revenueRateIndex),

                        BudgetCostRate =
                            reader.GetDouble(budgetRateIndex),

                        Currency =
                            reader.GetString(currencyIndex),

                        HasRate =
                            reader.GetInt32(hasRateIndex) == 1
                    });
            }

            return results;
        }

        public void SaveRate(
    WorkItemRateRow item)
        {
            if (string.IsNullOrWhiteSpace(item.Id))
            {
                throw new ArgumentException(
                    "The work-item ID is missing.");
            }

            if (string.IsNullOrWhiteSpace(item.Unit))
            {
                throw new ArgumentException(
                    "The measurement unit is required.");
            }

            if (item.RevenueRate < 0 ||
                item.BudgetCostRate < 0)
            {
                throw new ArgumentException(
                    "Revenue and budget rates cannot be negative.");
            }

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var transaction =
                connection.BeginTransaction();

            try
            {
                string now =
                    DateTime.UtcNow.ToString("O");

                // Save editable work-item information.
                using (var updateWorkItem =
                       connection.CreateCommand())
                {
                    updateWorkItem.Transaction =
                        transaction;

                    updateWorkItem.CommandText = """
                UPDATE WorkItems
                SET
                    WorkCode = $workCode,
                    Unit = $unit,
                    UpdatedAt = $updatedAt
                WHERE Id = $workItemId;
                """;

                    updateWorkItem.Parameters.AddWithValue(
                        "$workCode",
                        string.IsNullOrWhiteSpace(item.WorkCode)
                            ? DBNull.Value
                            : item.WorkCode.Trim());

                    updateWorkItem.Parameters.AddWithValue(
                        "$unit",
                        item.Unit.Trim());

                    updateWorkItem.Parameters.AddWithValue(
                        "$updatedAt",
                        now);

                    updateWorkItem.Parameters.AddWithValue(
                        "$workItemId",
                        item.Id);

                    int updatedWorkItems =
                        updateWorkItem.ExecuteNonQuery();

                    if (updatedWorkItems == 0)
                    {
                        throw new InvalidOperationException(
                            "The selected work item was not found.");
                    }
                }

                // Find the existing fixed rate, if any.
                string? existingRateId = null;

                using (var findRate =
                       connection.CreateCommand())
                {
                    findRate.Transaction =
                        transaction;

                    findRate.CommandText = """
                SELECT Id
                FROM WorkItemRates
                WHERE WorkItemId = $workItemId
                  AND IsActive = 1
                ORDER BY UpdatedAt DESC
                LIMIT 1;
                """;

                    findRate.Parameters.AddWithValue(
                        "$workItemId",
                        item.Id);

                    object? result =
                        findRate.ExecuteScalar();

                    if (result is not null &&
                        result != DBNull.Value)
                    {
                        existingRateId =
                            result.ToString();
                    }
                }

                if (!string.IsNullOrWhiteSpace(
                        existingRateId))
                {
                    // Update the fixed rate.
                    using var updateRate =
                        connection.CreateCommand();

                    updateRate.Transaction =
                        transaction;

                    updateRate.CommandText = """
                UPDATE WorkItemRates
                SET
                    RevenueRate = $revenueRate,
                    BudgetCostRate = $budgetCostRate,
                    Currency = $currency,

                    -- Work-item rates are fixed for the whole project.
                    EffectiveFrom = $effectiveFrom,
                    EffectiveTo = NULL,

                    IsActive = 1,
                    UpdatedAt = $updatedAt
                WHERE Id = $rateId;
                """;

                    updateRate.Parameters.AddWithValue(
                        "$revenueRate",
                        item.RevenueRate);

                    updateRate.Parameters.AddWithValue(
                        "$budgetCostRate",
                        item.BudgetCostRate);

                    updateRate.Parameters.AddWithValue(
                        "$currency",
                        string.IsNullOrWhiteSpace(item.Currency)
                            ? "SGD"
                            : item.Currency.Trim().ToUpperInvariant());

                    updateRate.Parameters.AddWithValue(
                        "$effectiveFrom",
                        "1900-01-01");

                    updateRate.Parameters.AddWithValue(
                        "$updatedAt",
                        now);

                    updateRate.Parameters.AddWithValue(
                        "$rateId",
                        existingRateId);

                    updateRate.ExecuteNonQuery();
                }
                else
                {
                    // First rate for this work item.
                    using var insertRate =
                        connection.CreateCommand();

                    insertRate.Transaction =
                        transaction;

                    insertRate.CommandText = """
                INSERT INTO WorkItemRates
                (
                    Id,
                    WorkItemId,
                    RevenueRate,
                    BudgetCostRate,
                    Currency,
                    EffectiveFrom,
                    EffectiveTo,
                    IsActive,
                    CreatedAt,
                    UpdatedAt
                )
                VALUES
                (
                    $id,
                    $workItemId,
                    $revenueRate,
                    $budgetCostRate,
                    $currency,
                    $effectiveFrom,
                    NULL,
                    1,
                    $createdAt,
                    $updatedAt
                );
                """;

                    insertRate.Parameters.AddWithValue(
                        "$id",
                        Guid.NewGuid().ToString());

                    insertRate.Parameters.AddWithValue(
                        "$workItemId",
                        item.Id);

                    insertRate.Parameters.AddWithValue(
                        "$revenueRate",
                        item.RevenueRate);

                    insertRate.Parameters.AddWithValue(
                        "$budgetCostRate",
                        item.BudgetCostRate);

                    insertRate.Parameters.AddWithValue(
                        "$currency",
                        string.IsNullOrWhiteSpace(item.Currency)
                            ? "SGD"
                            : item.Currency.Trim().ToUpperInvariant());

                    // The rates are fixed from the project beginning.
                    insertRate.Parameters.AddWithValue(
                        "$effectiveFrom",
                        "1900-01-01");

                    insertRate.Parameters.AddWithValue(
                        "$createdAt",
                        now);

                    insertRate.Parameters.AddWithValue(
                        "$updatedAt",
                        now);

                    insertRate.ExecuteNonQuery();
                }

                transaction.Commit();

                item.Currency =
                    string.IsNullOrWhiteSpace(item.Currency)
                        ? "SGD"
                        : item.Currency.Trim().ToUpperInvariant();

                item.HasRate = true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public List<ProgressFinancialItem> GetPeriodFinancialProgress(
    string projectId,
    string startDate,
    string endDate)
        {
            var results =
                new List<ProgressFinancialItem>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        WITH BaselineReport AS
        (
            SELECT Id
            FROM DailyReports
            WHERE ProjectId = $projectId
              AND ReportDate < $startDate
            ORDER BY ReportDate DESC
            LIMIT 1
        ),

        EndingReport AS
        (
            SELECT Id
            FROM DailyReports
            WHERE ProjectId = $projectId
              AND ReportDate <= $endDate
            ORDER BY ReportDate DESC
            LIMIT 1
        ),

        BaselineProgress AS
        (
            SELECT
                mapping.WorkItemId,
                SUM(COALESCE(progress.ActualTotal, 0))
                    AS ActualTotal
            FROM ProgressRecords progress
            INNER JOIN ProgressWorkItemMappings mapping
                ON mapping.ProgressRecordId = progress.Id
            WHERE progress.DailyReportId =
                (SELECT Id FROM BaselineReport)
            GROUP BY mapping.WorkItemId
        ),

        EndingProgress AS
        (
            SELECT
                mapping.WorkItemId,
                SUM(COALESCE(progress.ActualTotal, 0))
                    AS ActualTotal,

                SUM(COALESCE(progress.PlannedTotal, 0))
                    AS PlannedTotal
            FROM ProgressRecords progress
            INNER JOIN ProgressWorkItemMappings mapping
                ON mapping.ProgressRecordId = progress.Id
            WHERE progress.DailyReportId =
                (SELECT Id FROM EndingReport)
            GROUP BY mapping.WorkItemId
        )

        SELECT
            workItem.Id,
            COALESCE(workItem.WorkCode, ''),
            workItem.Area,
            workItem.Activity,
            COALESCE(workItem.TargetLocation, ''),
            COALESCE(workItem.Unit, ''),
            COALESCE(
                ending.PlannedTotal,
                workItem.PlannedQuantity
            ),
            COALESCE(baseline.ActualTotal, 0),
            COALESCE(ending.ActualTotal, 0),

            COALESCE(rate.RevenueRate, 0),
            COALESCE(rate.BudgetCostRate, 0),

            CASE
                WHEN rate.Id IS NULL THEN 0
                ELSE 1
            END

        FROM WorkItems workItem

        LEFT JOIN BaselineProgress baseline
            ON baseline.WorkItemId = workItem.Id

        LEFT JOIN EndingProgress ending
            ON ending.WorkItemId = workItem.Id

        LEFT JOIN WorkItemRates rate
            ON rate.Id =
            (
                SELECT rate2.Id
                FROM WorkItemRates rate2
                WHERE rate2.WorkItemId = workItem.Id
                  AND rate2.IsActive = 1
                ORDER BY
                    rate2.UpdatedAt DESC,
                    rate2.CreatedAt DESC
                LIMIT 1
            )

        WHERE workItem.ProjectId = $projectId
          AND workItem.IsActive = 1
          AND ending.WorkItemId IS NOT NULL

        ORDER BY
            workItem.Area,
            workItem.Activity,
            workItem.TargetLocation;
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
                double startingActual =
                    reader.IsDBNull(7)
                        ? 0
                        : reader.GetDouble(7);

                double endingActual =
                    reader.IsDBNull(8)
                        ? 0
                        : reader.GetDouble(8);

                double periodQuantity =
                    endingActual - startingActual;

                double revenueRate =
                    reader.IsDBNull(9)
                        ? 0
                        : reader.GetDouble(9);

                double budgetRate =
                    reader.IsDBNull(10)
                        ? 0
                        : reader.GetDouble(10);

                double? plannedQuantity =
                    reader.IsDBNull(6)
                        ? null
                        : reader.GetDouble(6);

                results.Add(
                    new ProgressFinancialItem
                    {
                        WorkItemId =
                            reader.GetString(0),

                        WorkCode =
                            reader.GetString(1),

                        Area =
                            reader.GetString(2),

                        Activity =
                            reader.GetString(3),

                        TargetLocation =
                            reader.GetString(4),

                        Unit =
                            reader.GetString(5),

                        PlannedQuantity =
                            plannedQuantity,

                        StartingActual =
                            startingActual,

                        EndingActual =
                            endingActual,

                        PeriodQuantity =
                            periodQuantity,

                        RevenueRate =
                            revenueRate,

                        BudgetCostRate =
                            budgetRate,

                        PeriodRevenue =
                            periodQuantity * revenueRate,

                        PeriodBudgetCost =
                            periodQuantity * budgetRate,

                        BudgetedMargin =
                            periodQuantity *
                            (revenueRate - budgetRate),

                        CompletionPercent =
                            plannedQuantity.HasValue &&
                            plannedQuantity.Value > 0
                                ? endingActual /
                                  plannedQuantity.Value * 100
                                : null,

                        HasRate =
                            reader.GetInt32(11) == 1
                    });
            }

            return results;
        }

        public List<OverallProgressPoint> GetOverallProgressTrend(
    string projectId,
    string startDate,
    string endDate)
        {
            var results = new List<OverallProgressPoint>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        WITH DailyWorkItemProgress AS
        (
            SELECT
                d.Id AS ReportId,
                d.ReportDate,
                mapping.WorkItemId,

                MAX(COALESCE(progress.ActualTotal, 0))
                    AS ActualTotal,

                MAX(COALESCE(
                    progress.PlannedTotal,
                    workItem.PlannedQuantity,
                    0
                )) AS PlannedTotal

            FROM DailyReports d

            INNER JOIN ProgressRecords progress
                ON progress.DailyReportId = d.Id

            INNER JOIN ProgressWorkItemMappings mapping
                ON mapping.ProgressRecordId = progress.Id

            INNER JOIN WorkItems workItem
                ON workItem.Id = mapping.WorkItemId

            WHERE d.ProjectId = $projectId
              AND d.ReportDate >= $startDate
              AND d.ReportDate <= $endDate

            GROUP BY
                d.Id,
                d.ReportDate,
                mapping.WorkItemId
        )

        SELECT
            daily.ReportDate,

            SUM(
                daily.ActualTotal *
                COALESCE(rate.RevenueRate, 0)
            ) AS EarnedValue,

            SUM(
                daily.PlannedTotal *
                COALESCE(rate.RevenueRate, 0)
            ) AS TotalContractValue,

            SUM(
                CASE
                    WHEN rate.Id IS NULL THEN 1
                    ELSE 0
                END
            ) AS MissingRateCount

        FROM DailyWorkItemProgress daily

        LEFT JOIN WorkItemRates rate
            ON rate.Id =
            (
                SELECT rate2.Id
                FROM WorkItemRates rate2
                WHERE rate2.WorkItemId =
                    daily.WorkItemId
                  AND rate2.IsActive = 1

                ORDER BY
                    rate2.UpdatedAt DESC,
                    rate2.CreatedAt DESC
                LIMIT 1
            )

        GROUP BY daily.ReportDate
        ORDER BY daily.ReportDate;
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
                string dateText =
                    reader.GetString(0);

                double earnedValue =
                    reader.IsDBNull(1)
                        ? 0
                        : reader.GetDouble(1);

                double totalContractValue =
                    reader.IsDBNull(2)
                        ? 0
                        : reader.GetDouble(2);

                int missingRateCount =
                    reader.IsDBNull(3)
                        ? 0
                        : Convert.ToInt32(
                            reader.GetInt64(3));

                results.Add(
                    new OverallProgressPoint
                    {
                        ReportDate =
                            DateTime.Parse(dateText),

                        EarnedValue =
                            earnedValue,

                        TotalContractValue =
                            totalContractValue,

                        ProgressPercent =
                            totalContractValue > 0
                                ? earnedValue /
                                  totalContractValue * 100
                                : 0,

                        MissingRateCount =
                            missingRateCount
                    });
            }

            return results;
        }

        public int RebuildWorkItemsFromProgress(
    string projectId)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var transaction =
                connection.BeginTransaction();

            try
            {
                // Remove mappings first because they reference WorkItems.
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;

                    command.CommandText = """
                DELETE FROM ProgressWorkItemMappings
                WHERE WorkItemId IN
                (
                    SELECT Id
                    FROM WorkItems
                    WHERE ProjectId = $projectId
                );
                """;

                    command.Parameters.AddWithValue(
                        "$projectId",
                        projectId);

                    command.ExecuteNonQuery();
                }

                // Remove rates belonging to the old generated work items.
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;

                    command.CommandText = """
                DELETE FROM WorkItemRates
                WHERE WorkItemId IN
                (
                    SELECT Id
                    FROM WorkItems
                    WHERE ProjectId = $projectId
                );
                """;

                    command.Parameters.AddWithValue(
                        "$projectId",
                        projectId);

                    command.ExecuteNonQuery();
                }

                // Remove the incorrectly location-split work items.
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;

                    command.CommandText = """
                DELETE FROM WorkItems
                WHERE ProjectId = $projectId;
                """;

                    command.Parameters.AddWithValue(
                        "$projectId",
                        projectId);

                    command.ExecuteNonQuery();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }

            // Recreate work items using the new Area + Activity grouping.
            return SyncWorkItemsFromProgress(projectId);
        }

        public List<ProgressChangeDriver>
    GetProgressChangeDrivers(
        string projectId,
        string previousDate,
        string currentDate)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        WITH PreviousData AS
        (
            SELECT
                COALESCE(TRIM(p.Area), '') AS Area,
                COALESCE(TRIM(p.Activity), '') AS Activity,
                COALESCE(TRIM(p.TargetLocation), '') AS TargetLocation,

                SUM(COALESCE(p.PlannedTotal, 0)) AS PlannedTotal,
                SUM(COALESCE(p.ActualTotal, 0)) AS ActualTotal

            FROM ProgressRecords p

            INNER JOIN DailyReports d
                ON d.Id = p.DailyReportId

            WHERE d.ProjectId = $projectId
              AND d.ReportDate = $previousDate

            GROUP BY
                COALESCE(TRIM(p.Area), ''),
                COALESCE(TRIM(p.Activity), ''),
                COALESCE(TRIM(p.TargetLocation), '')
        ),

        CurrentData AS
        (
            SELECT
                COALESCE(TRIM(p.Area), '') AS Area,
                COALESCE(TRIM(p.Activity), '') AS Activity,
                COALESCE(TRIM(p.TargetLocation), '') AS TargetLocation,

                SUM(COALESCE(p.PlannedTotal, 0)) AS PlannedTotal,
                SUM(COALESCE(p.ActualTotal, 0)) AS ActualTotal

            FROM ProgressRecords p

            INNER JOIN DailyReports d
                ON d.Id = p.DailyReportId

            WHERE d.ProjectId = $projectId
              AND d.ReportDate = $currentDate

            GROUP BY
                COALESCE(TRIM(p.Area), ''),
                COALESCE(TRIM(p.Activity), ''),
                COALESCE(TRIM(p.TargetLocation), '')
        ),

        Combined AS
        (
            SELECT
                previous.Area,
                previous.Activity,
                previous.TargetLocation,

                previous.PlannedTotal AS PreviousPlanned,
                COALESCE(current.PlannedTotal, 0) AS CurrentPlanned,

                previous.ActualTotal AS PreviousActual,
                COALESCE(current.ActualTotal, 0) AS CurrentActual

            FROM PreviousData previous

            LEFT JOIN CurrentData current
                ON current.Area = previous.Area
               AND current.Activity = previous.Activity
               AND current.TargetLocation =
                   previous.TargetLocation

            UNION ALL

            SELECT
                current.Area,
                current.Activity,
                current.TargetLocation,

                0 AS PreviousPlanned,
                current.PlannedTotal AS CurrentPlanned,

                0 AS PreviousActual,
                current.ActualTotal AS CurrentActual

            FROM CurrentData current

            LEFT JOIN PreviousData previous
                ON previous.Area = current.Area
               AND previous.Activity = current.Activity
               AND previous.TargetLocation =
                   current.TargetLocation

            WHERE previous.Area IS NULL
        )

        SELECT
            Area,
            Activity,
            TargetLocation,

            PreviousPlanned,
            CurrentPlanned,

            PreviousActual,
            CurrentActual

        FROM Combined

        WHERE
            ABS(CurrentPlanned - PreviousPlanned) > 0.000001
            OR
            ABS(CurrentActual - PreviousActual) > 0.000001

        ORDER BY
            ABS(CurrentPlanned - PreviousPlanned) DESC,
            ABS(CurrentActual - PreviousActual) DESC;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$previousDate",
                previousDate);

            command.Parameters.AddWithValue(
                "$currentDate",
                currentDate);

            using var reader =
                command.ExecuteReader();

            var results =
                new List<ProgressChangeDriver>();

            while (reader.Read())
            {
                results.Add(
                    new ProgressChangeDriver
                    {
                        Area =
                            reader.GetString(0),

                        Activity =
                            reader.GetString(1),

                        TargetLocation =
                            reader.GetString(2),

                        PreviousPlanned =
                            Convert.ToDouble(
                                reader.GetValue(3)),

                        CurrentPlanned =
                            Convert.ToDouble(
                                reader.GetValue(4)),

                        PreviousActual =
                            Convert.ToDouble(
                                reader.GetValue(5)),

                        CurrentActual =
                            Convert.ToDouble(
                                reader.GetValue(6))
                    });
            }

            return results;
        }
    }
}