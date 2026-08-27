using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Project_Manager.Desktop.Models;

namespace Project_Manager.Desktop.Services
{
    /// <summary>
    /// Defines the project-data functions that may eventually
    /// be exposed to the AI as tools.
    ///
    /// The AI should use this class instead of directly accessing
    /// repositories or ProjectDataToolService.
    /// </summary>
    public sealed class ProjectToolCatalog
    {
        private readonly ProjectDataToolService
            _projectDataToolService;

        public ProjectToolCatalog(
            ProjectDataToolService projectDataToolService)
        {
            _projectDataToolService =
                projectDataToolService;
        }

        /// <summary>
        /// Returns information about the latest imported
        /// daily report for the current project.
        /// </summary>
        public LatestReportInfo GetLatestReport()
        {
            return _projectDataToolService
                .GetLatestReport(
                    DatabaseService.DefaultProjectId);
        }

        /// <summary>
        /// Returns the earliest and latest available
        /// report dates for the current project.
        /// </summary>
        public AvailableReportRange
            GetAvailableReportRange()
        {
            return _projectDataToolService
                .GetAvailableReportRange(
                    DatabaseService.DefaultProjectId);
        }

        /// <summary>
        /// Returns overall project progress statistics
        /// for the specified reporting period.
        /// </summary>
        public ProgressSummary GetProgressSummary(
            string startDate,
            string endDate)
        {
            return _projectDataToolService
                .GetProgressSummary(
                    DatabaseService.DefaultProjectId,
                    startDate,
                    endDate);
        }

        /// <summary>
        /// Returns fuel consumption and cost information
        /// for the specified reporting period.
        ///
        /// fuelType may be empty to include all fuel types.
        /// </summary>
        public ProjectFuelSummary GetFuelSummary(
            string startDate,
            string endDate,
            string fuelType = "")
        {
            return _projectDataToolService
                .GetFuelSummary(
                    DatabaseService.DefaultProjectId,
                    startDate,
                    endDate,
                    fuelType);
        }

        /// <summary>
        /// Returns how daily fuel consumption changed
        /// across the specified reporting period.
        /// </summary>
        public FuelChangeSummary GetFuelChange(
            string startDate,
            string endDate,
            string fuelType = "")
        {
            return _projectDataToolService
                .GetFuelChange(
                    DatabaseService.DefaultProjectId,
                    startDate,
                    endDate,
                    fuelType);
        }
    }
}