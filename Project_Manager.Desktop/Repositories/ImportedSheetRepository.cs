using Project_Manager.Desktop.Services;
using System;
using System.Collections.Generic;

namespace Project_Manager.Desktop.Repositories
{
    /// <summary>
    /// Read operations used to determine which worksheets were already imported.
    /// </summary>
    public sealed class ImportedSheetRepository
    {
        private readonly DatabaseService _databaseService;

        public ImportedSheetRepository(
            DatabaseService databaseService)
        {
            _databaseService = databaseService
                ?? throw new ArgumentNullException(
                    nameof(databaseService));
        }

        public HashSet<string> GetImportedSheetNames(
            string projectId)
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException(
                    "Project ID cannot be empty.",
                    nameof(projectId));
            }

            var importedNames =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            using var connection =
                _databaseService.GetConnection();

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText =
                """
                SELECT SheetName
                FROM ImportedSheets
                WHERE ProjectId = $projectId
                  AND Status = 'Imported';
                """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            using var reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                {
                    importedNames.Add(
                        reader.GetString(0));
                }
            }

            return importedNames;
        }

        public int GetImportedSheetCount(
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
                FROM ImportedSheets
                WHERE ProjectId = $projectId
                  AND Status = 'Imported';
                """;

            command.Parameters.AddWithValue(
                "$projectId",
                projectId);

            return Convert.ToInt32(
                command.ExecuteScalar());
        }
    }
}
