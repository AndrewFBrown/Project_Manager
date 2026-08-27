using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace Project_Manager.Desktop.Services
{
    /// <summary>
    /// Owns the SQLite file location, connection creation, and schema initialization.
    /// </summary>
    public sealed class DatabaseService
    {
        public const string DefaultProjectId =
            "8d457a61-426c-4c78-87e8-e644b7b714c6";

        public string GetDatabasePath()
        {
            string dataDirectory = Path.Combine(
                AppContext.BaseDirectory,
                "Data");

            Directory.CreateDirectory(dataDirectory);

            return Path.Combine(
                dataDirectory,
                "project_manager.db");
        }

        public SqliteConnection GetConnection()
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = GetDatabasePath(),
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true,
                DefaultTimeout = 30
            };

            return new SqliteConnection(builder.ToString());
        }

        public void InitializeDatabase()
        {
            using var connection = GetConnection();
            connection.Open();

            ConfigureDatabase(connection);

            CreateProjectsTable(connection);
            CreateImportBatchesTable(connection);
            CreateImportedSheetsTable(connection);
            CreateDailyReportsTable(connection);
            CreateProgressRecordsTable(connection);
            CreateCommercialTables(connection);
            CreateEquipmentRecordsTable(connection);
            CreatePersonnelRecordsTable(connection);
            CreateActivityRecordsTable(connection);
            CreateIndexes(connection);
            CreateFuelTables(connection);

            EnsureDefaultProject(connection);
        }

        private static void ConfigureDatabase(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = NORMAL;
                PRAGMA busy_timeout = 30000;
                PRAGMA foreign_keys = ON;
                """);
        }

        private static void CreateProjectsTable(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE TABLE IF NOT EXISTS Projects (
                    Id TEXT PRIMARY KEY,
                    ProjectCode TEXT NOT NULL UNIQUE,
                    ProjectName TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL
                );
                """);
        }

        private static void CreateImportBatchesTable(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE TABLE IF NOT EXISTS ImportBatches (
                    Id TEXT PRIMARY KEY,
                    ProjectId TEXT NOT NULL,
                    SourceFileName TEXT NOT NULL,
                    SourceFilePath TEXT,
                    FileHash TEXT,
                    StartedAt TEXT NOT NULL,
                    CompletedAt TEXT,
                    Status TEXT NOT NULL,
                    ImportedCount INTEGER NOT NULL DEFAULT 0,
                    SkippedCount INTEGER NOT NULL DEFAULT 0,
                    FailedCount INTEGER NOT NULL DEFAULT 0,
                    Message TEXT,

                    FOREIGN KEY (ProjectId)
                        REFERENCES Projects(Id)
                );
                """);
        }

        private static void CreateImportedSheetsTable(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE TABLE IF NOT EXISTS ImportedSheets (
                    Id TEXT PRIMARY KEY,
                    ImportBatchId TEXT NOT NULL,
                    ProjectId TEXT NOT NULL,
                    SheetName TEXT NOT NULL,
                    ReportDate TEXT,
                    ParserVersion TEXT NOT NULL,
                    ImportedAt TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    Message TEXT,

                    FOREIGN KEY (ImportBatchId)
                        REFERENCES ImportBatches(Id),

                    FOREIGN KEY (ProjectId)
                        REFERENCES Projects(Id),

                    UNIQUE (ProjectId, SheetName)
                );
                """);
        }

        private static void CreateDailyReportsTable(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE TABLE IF NOT EXISTS DailyReports (
                    Id TEXT PRIMARY KEY,
                    ProjectId TEXT NOT NULL,
                    ImportedSheetId TEXT NOT NULL,

                    SheetName TEXT NOT NULL,
                    ReportNo TEXT,
                    ProjectStartDate TEXT,
                    ProjectCompletionDate TEXT,
                    RemainingDays REAL,
                    ReportDate TEXT,

                    TotalEquipmentNos REAL,
                    TotalEquipmentVolume REAL,
                    TotalPersonnel REAL,

                    CreatedAt TEXT NOT NULL,

                    FOREIGN KEY (ProjectId)
                        REFERENCES Projects(Id),

                    FOREIGN KEY (ImportedSheetId)
                        REFERENCES ImportedSheets(Id)
                        ON DELETE CASCADE,

                    UNIQUE (ProjectId, SheetName)
                );
                """);
        }

        private static void CreateProgressRecordsTable(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE TABLE IF NOT EXISTS ProgressRecords (
                    Id TEXT PRIMARY KEY,
                    DailyReportId TEXT NOT NULL,

                    Area TEXT,
                    Activity TEXT NOT NULL,
                    TargetLocation TEXT,
                    TargetVolume REAL,
                    AchievedLocation TEXT,
                    AchievedVolume REAL,
                    DailyProgress REAL,
                    CumulativeLocation TEXT,
                    PlannedTotal REAL,
                    ActualTotal REAL,
                    RawCompletionPercent TEXT,
                    CompletionPercent REAL,

                    SequenceNumber INTEGER NOT NULL,

                    FOREIGN KEY (DailyReportId)
                        REFERENCES DailyReports(Id)
                        ON DELETE CASCADE
                );
                """);
        }

        private static void CreateEquipmentRecordsTable(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE TABLE IF NOT EXISTS EquipmentRecords (
                    Id TEXT PRIMARY KEY,
                    DailyReportId TEXT NOT NULL,

                    Equipment TEXT NOT NULL,
                    Capacity TEXT,
                    Nos REAL,
                    Volume REAL,
                    Remarks TEXT,

                    SequenceNumber INTEGER NOT NULL,

                    FOREIGN KEY (DailyReportId)
                        REFERENCES DailyReports(Id)
                        ON DELETE CASCADE
                );
                """);
        }

        private static void CreatePersonnelRecordsTable(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE TABLE IF NOT EXISTS PersonnelRecords (
                    Id TEXT PRIMARY KEY,
                    DailyReportId TEXT NOT NULL,

                    Role TEXT NOT NULL,
                    Name TEXT,
                    Person REAL,
                    Remarks TEXT,

                    SequenceNumber INTEGER NOT NULL,

                    FOREIGN KEY (DailyReportId)
                        REFERENCES DailyReports(Id)
                        ON DELETE CASCADE
                );
                """);
        }

        private static void CreateActivityRecordsTable(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE TABLE IF NOT EXISTS ActivityRecords (
                    Id TEXT PRIMARY KEY,
                    DailyReportId TEXT NOT NULL,

                    ActivityDescription TEXT NOT NULL,
                    Location TEXT,

                    SequenceNumber INTEGER NOT NULL,

                    FOREIGN KEY (DailyReportId)
                        REFERENCES DailyReports(Id)
                        ON DELETE CASCADE
                );
                """);
        }

        private static void CreateIndexes(
            SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
                CREATE INDEX IF NOT EXISTS
                    IX_ImportBatches_Project_StartedAt
                ON ImportBatches(ProjectId, StartedAt);

                CREATE INDEX IF NOT EXISTS
                    IX_ImportedSheets_Project_SheetName
                ON ImportedSheets(ProjectId, SheetName);

                CREATE INDEX IF NOT EXISTS
                    IX_DailyReports_Project_ReportDate
                ON DailyReports(ProjectId, ReportDate);

                CREATE INDEX IF NOT EXISTS
                    IX_ProgressRecords_DailyReportId
                ON ProgressRecords(DailyReportId);

                CREATE INDEX IF NOT EXISTS
                    IX_EquipmentRecords_DailyReportId
                ON EquipmentRecords(DailyReportId);

                CREATE INDEX IF NOT EXISTS
                    IX_PersonnelRecords_DailyReportId
                ON PersonnelRecords(DailyReportId);

                CREATE INDEX IF NOT EXISTS
                    IX_ActivityRecords_DailyReportId
                ON ActivityRecords(DailyReportId);
                """);
        }

        private static void EnsureDefaultProject(
            SqliteConnection connection)
        {
            using var command = connection.CreateCommand();

            command.CommandText =
                """
                INSERT OR IGNORE INTO Projects
                (
                    Id,
                    ProjectCode,
                    ProjectName,
                    Status,
                    CreatedAt
                )
                VALUES
                (
                    $id,
                    $projectCode,
                    $projectName,
                    $status,
                    $createdAt
                );
                """;

            command.Parameters.AddWithValue(
                "$id",
                DefaultProjectId);

            command.Parameters.AddWithValue(
                "$projectCode",
                "SHORE-001");

            command.Parameters.AddWithValue(
                "$projectName",
                "Shore Protection");

            command.Parameters.AddWithValue(
                "$status",
                "Active");

            command.Parameters.AddWithValue(
                "$createdAt",
                DateTime.UtcNow.ToString("O"));

            command.ExecuteNonQuery();
        }

        private static void ExecuteNonQuery(
            SqliteConnection connection,
            string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private static void CreateCommercialTables(
    SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
        CREATE TABLE IF NOT EXISTS WorkItems (
            Id TEXT PRIMARY KEY,
            ProjectId TEXT NOT NULL,

            NormalizedKey TEXT NOT NULL,
            WorkCode TEXT,

            Area TEXT NOT NULL,
            Activity TEXT NOT NULL,
            TargetLocation TEXT,

            Description TEXT,
            Unit TEXT,
            PlannedQuantity REAL,

            IsActive INTEGER NOT NULL DEFAULT 1,
            CreatedAt TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL,

            FOREIGN KEY (ProjectId)
                REFERENCES Projects(Id),

            UNIQUE (ProjectId, NormalizedKey)
        );

        CREATE TABLE IF NOT EXISTS WorkItemRates (
            Id TEXT PRIMARY KEY,
            WorkItemId TEXT NOT NULL,

            RevenueRate REAL NOT NULL DEFAULT 0,
            BudgetCostRate REAL NOT NULL DEFAULT 0,
            Currency TEXT NOT NULL DEFAULT 'SGD',

            EffectiveFrom TEXT NOT NULL,
            EffectiveTo TEXT,
            IsActive INTEGER NOT NULL DEFAULT 1,

            CreatedAt TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL,

            FOREIGN KEY (WorkItemId)
                REFERENCES WorkItems(Id)
                ON DELETE CASCADE
        );

        CREATE TABLE IF NOT EXISTS ProgressWorkItemMappings (
            ProgressRecordId TEXT PRIMARY KEY,
            WorkItemId TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,

            FOREIGN KEY (ProgressRecordId)
                REFERENCES ProgressRecords(Id)
                ON DELETE CASCADE,

            FOREIGN KEY (WorkItemId)
                REFERENCES WorkItems(Id)
                ON DELETE CASCADE
        );

        CREATE INDEX IF NOT EXISTS
            IX_WorkItems_ProjectId
        ON WorkItems(ProjectId);

        CREATE INDEX IF NOT EXISTS
            IX_WorkItemRates_WorkItemId
        ON WorkItemRates(WorkItemId);

        CREATE INDEX IF NOT EXISTS
            IX_ProgressMappings_WorkItemId
        ON ProgressWorkItemMappings(WorkItemId);
        """);
        }

        private static void CreateFuelTables(
    SqliteConnection connection)
        {
            ExecuteNonQuery(
                connection,
                """
        CREATE TABLE IF NOT EXISTS EquipmentFuelMappings
        (
            Id TEXT PRIMARY KEY,
            ProjectId TEXT NOT NULL,

            EquipmentName TEXT NOT NULL,
            NormalizedEquipmentName TEXT NOT NULL,
            FuelType TEXT NOT NULL,

            CreatedAt TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL,

            FOREIGN KEY (ProjectId)
                REFERENCES Projects(Id),

            UNIQUE
            (
                ProjectId,
                NormalizedEquipmentName
            )
        );

        CREATE TABLE IF NOT EXISTS FuelPricePeriods
        (
            Id TEXT PRIMARY KEY,
            ProjectId TEXT NOT NULL,

            FuelType TEXT NOT NULL,
            PricePerLitre REAL NOT NULL,
            Currency TEXT NOT NULL DEFAULT 'SGD',

            ValidFrom TEXT NOT NULL,
            ValidTo TEXT NOT NULL,

            Remarks TEXT,
            CreatedAt TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL,

            FOREIGN KEY (ProjectId)
                REFERENCES Projects(Id),

            CHECK
            (
                FuelType IN
                (
                    'DIESEL',
                    'MGO',
                    'PETROL'
                )
            ),

            CHECK (PricePerLitre >= 0),
            CHECK (ValidFrom <= ValidTo)
        );

        CREATE INDEX IF NOT EXISTS
            IX_FuelPricePeriods_Lookup
        ON FuelPricePeriods
        (
            ProjectId,
            FuelType,
            ValidFrom,
            ValidTo
        );

        CREATE TABLE IF NOT EXISTS EquipmentFuelTypes
        (
            Id TEXT PRIMARY KEY,
            ProjectId TEXT NOT NULL,

            EquipmentName TEXT NOT NULL,
            FuelType TEXT NOT NULL,

            CreatedAt TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL,

            FOREIGN KEY (ProjectId)
                REFERENCES Projects(Id),

            UNIQUE
            (
                ProjectId,
                EquipmentName
            ),

            CHECK
            (
                FuelType IN
                (
                    'DIESEL',
                    'MGO',
                    'PETROL'
                )
            )
        );
        """);
        }
    }
}
