using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Services;
using System;
using System.Collections.Generic;

namespace Project_Manager.Desktop.Repositories
{
    public sealed class FuelRepository
    {
        private readonly DatabaseService _databaseService;

        public FuelRepository(
            DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        public void SaveFuelPricePeriod(
            string projectId,
            FuelPricePeriod period)
        {
            if (string.IsNullOrWhiteSpace(period.FuelType))
            {
                throw new ArgumentException(
                    "Fuel type is required.");
            }

            if (period.PricePerLitre < 0)
            {
                throw new ArgumentException(
                    "Fuel price cannot be negative.");
            }

            if (period.ValidFrom.Date >
                period.ValidTo.Date)
            {
                throw new ArgumentException(
                    "Valid-from date cannot be later than valid-to date.");
            }

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            string periodId =
                string.IsNullOrWhiteSpace(period.Id)
                    ? Guid.NewGuid().ToString()
                    : period.Id;

            // Prevent overlapping periods for the same fuel type.
            using (var overlapCommand =
                   connection.CreateCommand())
            {
                overlapCommand.CommandText = """
                    SELECT COUNT(*)
                    FROM FuelPricePeriods
                    WHERE ProjectId = $projectId
                      AND FuelType = $fuelType
                      AND Id <> $id
                      AND ValidFrom <= $validTo
                      AND ValidTo >= $validFrom;
                    """;

                overlapCommand.Parameters.AddWithValue(
                    "$projectId",
                    projectId);

                overlapCommand.Parameters.AddWithValue(
                    "$fuelType",
                    period.FuelType);

                overlapCommand.Parameters.AddWithValue(
                    "$id",
                    periodId);

                overlapCommand.Parameters.AddWithValue(
                    "$validFrom",
                    period.ValidFrom.ToString("yyyy-MM-dd"));

                overlapCommand.Parameters.AddWithValue(
                    "$validTo",
                    period.ValidTo.ToString("yyyy-MM-dd"));

                long overlapCount =
                    Convert.ToInt64(
                        overlapCommand.ExecuteScalar());

                if (overlapCount > 0)
                {
                    throw new InvalidOperationException(
                        $"The selected period overlaps another " +
                        $"{period.FuelType} price period.");
                }
            }

            string now =
                DateTime.UtcNow.ToString("O");

            using var command =
                connection.CreateCommand();

            command.CommandText = """
                INSERT INTO FuelPricePeriods
                (
                    Id,
                    ProjectId,
                    FuelType,
                    PricePerLitre,
                    Currency,
                    ValidFrom,
                    ValidTo,
                    Remarks,
                    CreatedAt,
                    UpdatedAt
                )
                VALUES
                (
                    $id,
                    $projectId,
                    $fuelType,
                    $pricePerLitre,
                    $currency,
                    $validFrom,
                    $validTo,
                    $remarks,
                    $createdAt,
                    $updatedAt
                )
                ON CONFLICT(Id)
                DO UPDATE SET
                    FuelType = excluded.FuelType,
                    PricePerLitre = excluded.PricePerLitre,
                    Currency = excluded.Currency,
                    ValidFrom = excluded.ValidFrom,
                    ValidTo = excluded.ValidTo,
                    Remarks = excluded.Remarks,
                    UpdatedAt = excluded.UpdatedAt;
                """;

            command.Parameters.AddWithValue(
                "$id",
                periodId);

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$fuelType",
                period.FuelType);

            command.Parameters.AddWithValue(
                "$pricePerLitre",
                period.PricePerLitre);

            command.Parameters.AddWithValue(
                "$currency",
                string.IsNullOrWhiteSpace(period.Currency)
                    ? "SGD"
                    : period.Currency);

            command.Parameters.AddWithValue(
                "$validFrom",
                period.ValidFrom.ToString("yyyy-MM-dd"));

            command.Parameters.AddWithValue(
                "$validTo",
                period.ValidTo.ToString("yyyy-MM-dd"));

            command.Parameters.AddWithValue(
                "$remarks",
                string.IsNullOrWhiteSpace(period.Remarks)
                    ? DBNull.Value
                    : period.Remarks);

            command.Parameters.AddWithValue(
                "$createdAt",
                now);

            command.Parameters.AddWithValue(
                "$updatedAt",
                now);

            command.ExecuteNonQuery();

            period.Id = periodId;
        }

        public List<FuelPricePeriod> GetFuelPricePeriods(
            string projectId)
        {
            var periods =
                new List<FuelPricePeriod>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
                SELECT
                    Id,
                    FuelType,
                    PricePerLitre,
                    Currency,
                    ValidFrom,
                    ValidTo,
                    COALESCE(Remarks, '')
                FROM FuelPricePeriods
                WHERE ProjectId = $projectId
                ORDER BY
                    FuelType,
                    ValidFrom DESC;
                """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                periods.Add(
                    new FuelPricePeriod
                    {
                        Id =
                            reader.GetString(0),

                        FuelType =
                            reader.GetString(1),

                        PricePerLitre =
                            reader.GetDouble(2),

                        Currency =
                            reader.GetString(3),

                        ValidFrom =
                            DateTime.Parse(
                                reader.GetString(4)),

                        ValidTo =
                            DateTime.Parse(
                                reader.GetString(5)),

                        Remarks =
                            reader.GetString(6)
                    });
            }

            return periods;
        }

        public double? GetApplicableFuelPrice(
            string projectId,
            string fuelType,
            DateTime reportDate)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
                SELECT PricePerLitre
                FROM FuelPricePeriods
                WHERE ProjectId = $projectId
                  AND FuelType = $fuelType
                  AND ValidFrom <= $reportDate
                  AND ValidTo >= $reportDate
                LIMIT 1;
                """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$fuelType",
                fuelType);

            command.Parameters.AddWithValue(
                "$reportDate",
                reportDate.ToString("yyyy-MM-dd"));

            object? result =
                command.ExecuteScalar();

            if (result is null ||
                result == DBNull.Value)
            {
                return null;
            }

            return Convert.ToDouble(result);
        }

        public void DeleteFuelPricePeriod(
            string periodId)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
                DELETE FROM FuelPricePeriods
                WHERE Id = $id;
                """;

            command.Parameters.AddWithValue(
                "$id",
                periodId);

            command.ExecuteNonQuery();
        }

        public int SyncEquipmentFuelTypes(
    string projectId)
        {
            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            string now =
                DateTime.UtcNow.ToString("O");

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        INSERT OR IGNORE INTO EquipmentFuelTypes
        (
            Id,
            ProjectId,
            EquipmentName,
            FuelType,
            CreatedAt,
            UpdatedAt
        )
        SELECT
            lower(hex(randomblob(16))),
            $projectId,
            TRIM(e.Equipment),

            CASE
                WHEN upper(e.Equipment) LIKE '%OUTBOARD%'
                    THEN 'PETROL'

                WHEN upper(e.Equipment) LIKE '%BOAT%'
                  OR upper(e.Equipment) LIKE '%BARGE%'
                  OR upper(e.Equipment) LIKE '%VESSEL%'
                  OR upper(e.Equipment) LIKE '%DREDGER%'
                    THEN 'MGO'

                ELSE 'DIESEL'
            END,

            $createdAt,
            $updatedAt

        FROM EquipmentRecords e

        INNER JOIN DailyReports d
            ON d.Id = e.DailyReportId

        WHERE d.ProjectId = $projectId
          AND e.Equipment IS NOT NULL
          AND TRIM(e.Equipment) <> ''

        GROUP BY TRIM(e.Equipment);
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            command.Parameters.AddWithValue(
                "$createdAt",
                now);

            command.Parameters.AddWithValue(
                "$updatedAt",
                now);

            return command.ExecuteNonQuery();
        }

        public List<EquipmentFuelTypeRow>
    GetEquipmentFuelTypes(
        string projectId)
        {
            var results =
                new List<EquipmentFuelTypeRow>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        SELECT
            Id,
            EquipmentName,
            FuelType
        FROM EquipmentFuelTypes
        WHERE ProjectId = $projectId
        ORDER BY EquipmentName;
        """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                results.Add(
                    new EquipmentFuelTypeRow
                    {
                        Id = reader.GetString(0),
                        EquipmentName = reader.GetString(1),
                        FuelType = reader.GetString(2)
                    });
            }

            return results;
        }

        public void SaveEquipmentFuelType(
    EquipmentFuelTypeRow item)
        {
            if (string.IsNullOrWhiteSpace(item.Id))
            {
                throw new ArgumentException(
                    "Equipment mapping ID is missing.");
            }

            string fuelType =
                item.FuelType
                    .Trim()
                    .ToUpperInvariant();

            if (fuelType is not
                ("DIESEL" or "MGO" or "PETROL"))
            {
                throw new ArgumentException(
                    "Fuel type must be DIESEL, MGO, or PETROL.");
            }

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        UPDATE EquipmentFuelTypes
        SET
            FuelType = $fuelType,
            UpdatedAt = $updatedAt
        WHERE Id = $id;
        """;

            command.Parameters.AddWithValue(
                "$fuelType",
                fuelType);

            command.Parameters.AddWithValue(
                "$updatedAt",
                DateTime.UtcNow.ToString("O"));

            command.Parameters.AddWithValue(
                "$id",
                item.Id);

            int updatedRows =
                command.ExecuteNonQuery();

            if (updatedRows == 0)
            {
                throw new InvalidOperationException(
                    "The equipment mapping was not found.");
            }

            item.FuelType = fuelType;
        }

        public List<FuelCostSummaryRow> GetPeriodFuelCosts(
    string projectId,
    string startDate,
    string endDate)
        {
            var results =
                new List<FuelCostSummaryRow>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        WITH FuelRows AS
        (
            SELECT
                TRIM(e.Equipment)
                    AS EquipmentName,

                COALESCE(e.Volume, 0)
                    AS FuelUsage,

                mapping.FuelType,
                price.PricePerLitre

            FROM EquipmentRecords e

            INNER JOIN DailyReports d
                ON d.Id = e.DailyReportId

            LEFT JOIN EquipmentFuelTypes mapping
                ON mapping.ProjectId = d.ProjectId
               AND UPPER(TRIM(mapping.EquipmentName))
                   = UPPER(TRIM(e.Equipment))

            LEFT JOIN FuelPricePeriods price
                ON price.ProjectId = d.ProjectId
               AND price.FuelType = mapping.FuelType
               AND d.ReportDate >= price.ValidFrom
               AND d.ReportDate <= price.ValidTo

            WHERE d.ProjectId = $projectId
              AND d.ReportDate >= $startDate
              AND d.ReportDate <= $endDate
              AND e.Equipment IS NOT NULL
              AND TRIM(e.Equipment) <> ''
        )

        SELECT
            EquipmentName,

            COALESCE(
                FuelType,
                'UNMAPPED'
            ) AS FuelType,

            SUM(FuelUsage)
                AS TotalFuelUsage,

            SUM(
                CASE
                    WHEN PricePerLitre IS NOT NULL
                    THEN FuelUsage
                    ELSE 0
                END
            ) AS PricedFuelUsage,

            SUM(
                CASE
                    WHEN PricePerLitre IS NOT NULL
                    THEN FuelUsage * PricePerLitre
                    ELSE 0
                END
            ) AS TotalFuelCost,

            CASE
                WHEN SUM(
                    CASE
                        WHEN PricePerLitre IS NOT NULL
                        THEN FuelUsage
                        ELSE 0
                    END
                ) > 0
                THEN
                    SUM(
                        CASE
                            WHEN PricePerLitre IS NOT NULL
                            THEN FuelUsage * PricePerLitre
                            ELSE 0
                        END
                    )
                    /
                    SUM(
                        CASE
                            WHEN PricePerLitre IS NOT NULL
                            THEN FuelUsage
                            ELSE 0
                        END
                    )
                ELSE NULL
            END AS AveragePricePerLitre,

            SUM(
                CASE
                    WHEN FuelUsage > 0
                     AND FuelType IS NULL
                    THEN 1
                    ELSE 0
                END
            ) AS MissingMappingRecords,

            SUM(
                CASE
                    WHEN FuelUsage > 0
                     AND FuelType IS NOT NULL
                     AND PricePerLitre IS NULL
                    THEN 1
                    ELSE 0
                END
            ) AS MissingPriceRecords

        FROM FuelRows

        GROUP BY
            EquipmentName,
            FuelType

        ORDER BY
            TotalFuelCost DESC,
            EquipmentName;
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
                results.Add(
                    new FuelCostSummaryRow
                    {
                        EquipmentName =
                            reader.IsDBNull(0)
                                ? string.Empty
                                : reader.GetString(0),

                        FuelType =
                            reader.IsDBNull(1)
                                ? "UNMAPPED"
                                : reader.GetString(1),

                        TotalFuelUsage =
                            reader.IsDBNull(2)
                                ? 0
                                : reader.GetDouble(2),

                        PricedFuelUsage =
                            reader.IsDBNull(3)
                                ? 0
                                : reader.GetDouble(3),

                        TotalFuelCost =
                            reader.IsDBNull(4)
                                ? 0
                                : reader.GetDouble(4),

                        AveragePricePerLitre =
                            reader.IsDBNull(5)
                                ? null
                                : reader.GetDouble(5),

                        MissingMappingRecords =
                            reader.IsDBNull(6)
                                ? 0
                                : Convert.ToInt32(
                                    reader.GetInt64(6)),

                        MissingPriceRecords =
                            reader.IsDBNull(7)
                                ? 0
                                : Convert.ToInt32(
                                    reader.GetInt64(7))
                    });
            }

            return results;
        }

        public List<DailyFuelChartPoint> GetDailyFuelChartPoints(
    string projectId,
    string startDate,
    string endDate)
        {
            var results =
                new List<DailyFuelChartPoint>();

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
        WITH FuelRows AS
        (
            SELECT
                d.ReportDate,

                COALESCE(e.Volume, 0)
                    AS FuelUsage,

                mapping.FuelType,

                price.PricePerLitre

            FROM EquipmentRecords e

            INNER JOIN DailyReports d
                ON d.Id = e.DailyReportId

            LEFT JOIN EquipmentFuelTypes mapping
                ON mapping.ProjectId = d.ProjectId

               AND UPPER(TRIM(mapping.EquipmentName))
                   =
                   UPPER(TRIM(e.Equipment))

            LEFT JOIN FuelPricePeriods price
                ON price.ProjectId = d.ProjectId

               AND price.FuelType =
                   mapping.FuelType

               AND d.ReportDate >=
                   price.ValidFrom

               AND d.ReportDate <=
                   price.ValidTo

            WHERE d.ProjectId = $projectId

              AND d.ReportDate >= $startDate
              AND d.ReportDate <= $endDate

              AND e.Equipment IS NOT NULL
              AND TRIM(e.Equipment) <> ''
        )

        SELECT
            ReportDate,

            SUM(
                CASE
                    WHEN FuelType = 'DIESEL'
                    THEN FuelUsage
                    ELSE 0
                END
            ) AS DieselUsage,

            SUM(
                CASE
                    WHEN FuelType = 'MGO'
                    THEN FuelUsage
                    ELSE 0
                END
            ) AS MgoUsage,

            SUM(
                CASE
                    WHEN FuelType = 'PETROL'
                    THEN FuelUsage
                    ELSE 0
                END
            ) AS PetrolUsage,

            SUM(FuelUsage)
                AS TotalUsage,

            SUM(
                CASE
                    WHEN PricePerLitre IS NOT NULL
                    THEN FuelUsage * PricePerLitre
                    ELSE 0
                END
            ) AS TotalFuelCost,

            SUM(
                CASE
                    WHEN FuelUsage > 0
                     AND FuelType IS NULL
                    THEN 1
                    ELSE 0
                END
            ) AS MissingMappingRecords,

            SUM(
                CASE
                    WHEN FuelUsage > 0
                     AND FuelType IS NOT NULL
                     AND PricePerLitre IS NULL
                    THEN 1
                    ELSE 0
                END
            ) AS MissingPriceRecords

        FROM FuelRows

        GROUP BY ReportDate

        ORDER BY ReportDate;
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
                if (!DateTime.TryParse(
                        reader.GetString(0),
                        out DateTime reportDate))
                {
                    continue;
                }

                results.Add(
                    new DailyFuelChartPoint
                    {
                        ReportDate =
                            reportDate,

                        DieselUsage =
                            reader.IsDBNull(1)
                                ? 0
                                : reader.GetDouble(1),

                        MgoUsage =
                            reader.IsDBNull(2)
                                ? 0
                                : reader.GetDouble(2),

                        PetrolUsage =
                            reader.IsDBNull(3)
                                ? 0
                                : reader.GetDouble(3),

                        TotalUsage =
                            reader.IsDBNull(4)
                                ? 0
                                : reader.GetDouble(4),

                        TotalFuelCost =
                            reader.IsDBNull(5)
                                ? 0
                                : reader.GetDouble(5),

                        MissingMappingRecords =
                            reader.IsDBNull(6)
                                ? 0
                                : Convert.ToInt32(
                                    reader.GetInt64(6)),

                        MissingPriceRecords =
                            reader.IsDBNull(7)
                                ? 0
                                : Convert.ToInt32(
                                    reader.GetInt64(7))
                    });
            }

            return results;
        }
    }
}