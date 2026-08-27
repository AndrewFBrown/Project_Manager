using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Repositories;
using System;
using System.Linq;

namespace Project_Manager.Desktop.Services
{
    public sealed class ProjectDataToolService
    {
        private readonly DailyReportRepository
            _dailyReportRepository;

        private readonly FuelRepository
            _fuelRepository;

        private readonly WorkItemRepository
            _workItemRepository;

        public ProjectDataToolService(
            DailyReportRepository dailyReportRepository,
            FuelRepository fuelRepository,
            WorkItemRepository workItemRepository)
        {
            _dailyReportRepository =
                dailyReportRepository;

            _fuelRepository =
                fuelRepository;

            _workItemRepository =
                workItemRepository;
        }

        public ProjectPeriodSummary GetPeriodSummary(
            string projectId,
            string startDate,
            string endDate)
        {
            var personnel =
                _dailyReportRepository
                    .GetPersonnelPeriodStatistics(
                        projectId,
                        startDate,
                        endDate);

            var fuelRows =
                _fuelRepository
                    .GetPeriodFuelCosts(
                        projectId,
                        startDate,
                        endDate);

            var financialItems =
                _workItemRepository
                    .GetPeriodFinancialProgress(
                        projectId,
                        startDate,
                        endDate);

            var progressTrend =
                _workItemRepository
                    .GetOverallProgressTrend(
                        projectId,
                        startDate,
                        endDate);

            var firstProgress =
                progressTrend.FirstOrDefault();

            var lastProgress =
                progressTrend.LastOrDefault();

            return new ProjectPeriodSummary
            {
                StartDate = startDate,
                EndDate = endDate,

                ReportCount =
                    personnel.ReportCount,

                StartingProgress =
                    firstProgress?.ProgressPercent,

                EndingProgress =
                    lastProgress?.ProgressPercent,

                ProgressChange =
                    firstProgress is null ||
                    lastProgress is null
                        ? null
                        : lastProgress.ProgressPercent -
                          firstProgress.ProgressPercent,

                TotalFuelUsage =
                    fuelRows.Sum(
                        item =>
                            item.TotalFuelUsage),

                TotalFuelCost =
                    fuelRows.Sum(
                        item =>
                            item.TotalFuelCost),

                AveragePersonnel =
                    personnel.AveragePersonnel,

                MaximumPersonnel =
                    personnel.MaximumPersonnel,

                MinimumPersonnel =
                    personnel.MinimumPersonnel,

                Revenue =
                    financialItems.Sum(
                        item =>
                            item.PeriodRevenue),

                BudgetCost =
                    financialItems.Sum(
                        item =>
                            item.PeriodBudgetCost),

                Margin =
                    financialItems.Sum(
                        item =>
                            item.BudgetedMargin),

                MissingRateCount =
                    financialItems.Count(
                        item =>
                            !item.HasRate),

                MissingFuelMappings =
                    fuelRows.Sum(
                        item =>
                            item.MissingMappingRecords),

                MissingFuelPrices =
                    fuelRows.Sum(
                        item =>
                            item.MissingPriceRecords)
            };
        }

        public ProjectFuelSummary GetFuelSummary(
    string projectId,
    string startDate,
    string endDate,
    string fuelType = "")
        {
            var rows =
                _fuelRepository
                    .GetPeriodFuelCosts(
                        projectId,
                        startDate,
                        endDate);

            if (!string.IsNullOrWhiteSpace(
                    fuelType))
            {
                rows =
                    rows
                        .Where(item =>
                            string.Equals(
                                item.FuelType,
                                fuelType,
                                StringComparison
                                    .OrdinalIgnoreCase))
                        .ToList();
            }

            var highestConsumer =
                rows
                    .OrderByDescending(
                        item =>
                            item.TotalFuelUsage)
                    .FirstOrDefault();

            return new ProjectFuelSummary
            {
                StartDate =
                    startDate,

                EndDate =
                    endDate,

                FuelType =
                    string.IsNullOrWhiteSpace(
                        fuelType)
                        ? "ALL"
                        : fuelType,

                TotalUsage =
                    rows.Sum(
                        item =>
                            item.TotalFuelUsage),

                TotalCost =
                    rows.Sum(
                        item =>
                            item.TotalFuelCost),

                HighestConsumptionEquipment =
                    highestConsumer
                        ?.EquipmentName
                    ?? string.Empty,

                HighestEquipmentUsage =
                    highestConsumer
                        ?.TotalFuelUsage
                    ?? 0,

                MissingMappingRecords =
                    rows.Sum(
                        item =>
                            item.MissingMappingRecords),

                MissingPriceRecords =
                    rows.Sum(
                        item =>
                            item.MissingPriceRecords)
            };
        }

        public FuelChangeSummary GetFuelChange(
            string projectId,
            string startDate,
            string endDate,
            string fuelType = "")
        {
            string normalizedFuelType =
                string.IsNullOrWhiteSpace(fuelType)
                    ? "ALL"
                    : fuelType.Trim().ToUpperInvariant();

            if (normalizedFuelType != "ALL" &&
                normalizedFuelType != "DIESEL" &&
                normalizedFuelType != "MGO" &&
                normalizedFuelType != "PETROL")
            {
                return new FuelChangeSummary
                {
                    StartDate = startDate,
                    EndDate = endDate,
                    FuelType = normalizedFuelType
                };
            }

            var points =
                _fuelRepository
                    .GetDailyFuelChartPoints(
                        projectId,
                        startDate,
                        endDate)
                    .OrderBy(item =>
                        item.ReportDate)
                    .ToList();

            if (points.Count == 0)
            {
                return new FuelChangeSummary
                {
                    StartDate = startDate,
                    EndDate = endDate,
                    FuelType = normalizedFuelType,
                    ReportingDays = 0
                };
            }

            double GetUsage(
                DailyFuelChartPoint point)
            {
                return normalizedFuelType switch
                {
                    "DIESEL" =>
                        point.DieselUsage,

                    "MGO" =>
                        point.MgoUsage,

                    "PETROL" =>
                        point.PetrolUsage,

                    _ =>
                        point.TotalUsage
                };
            }

            var dailyUsage =
                points
                    .Select(point =>
                        new DailyFuelUsage
                        {
                            ReportDate =
                                point.ReportDate
                                    .ToString("yyyy-MM-dd"),

                            Usage =
                                GetUsage(point)
                        })
                    .ToList();

            var first =
                dailyUsage.First();

            var last =
                dailyUsage.Last();

            var highest =
                dailyUsage
                    .OrderByDescending(item =>
                        item.Usage)
                    .First();

            var lowest =
                dailyUsage
                    .OrderBy(item =>
                        item.Usage)
                    .First();

            double usageChange =
                last.Usage -
                first.Usage;

            double? usageChangePercent =
                Math.Abs(first.Usage) < 0.000001
                    ? null
                    : usageChange /
                      first.Usage *
                      100.0;

            return new FuelChangeSummary
            {
                StartDate =
                    startDate,

                EndDate =
                    endDate,

                FuelType =
                    normalizedFuelType,

                ReportingDays =
                    dailyUsage.Count,

                FirstReportDate =
                    first.ReportDate,

                FirstReportUsage =
                    first.Usage,

                LastReportDate =
                    last.ReportDate,

                LastReportUsage =
                    last.Usage,

                UsageChange =
                    usageChange,

                UsageChangePercent =
                    usageChangePercent,

                TotalUsage =
                    dailyUsage.Sum(item =>
                        item.Usage),

                HighestUsageDate =
                    highest.ReportDate,

                HighestDailyUsage =
                    highest.Usage,

                LowestUsageDate =
                    lowest.ReportDate,

                LowestDailyUsage =
                    lowest.Usage,

                DailyUsage =
                    dailyUsage
            };
        }

        public LatestReportInfo GetLatestReport(
    string projectId)
        {
            return _dailyReportRepository
                .GetLatestReport(
                    projectId);
        }

        public AvailableReportRange GetAvailableReportRange(
    string projectId)
        {
            return _dailyReportRepository
                .GetAvailableReportRange(
                    projectId);
        }

        public ProgressSummary GetProgressSummary(
    string projectId,
    string startDate,
    string endDate)
        {
            if (!DateTime.TryParse(
                    startDate,
                    out DateTime parsedStartDate) ||
                !DateTime.TryParse(
                    endDate,
                    out DateTime parsedEndDate))
            {
                return new ProgressSummary
                {
                    StartDate = startDate,
                    EndDate = endDate
                };
            }

            // Retrieve progress history up to the requested end date.
            // We need reports before the requested start date so that
            // the first requested day's progress can be calculated
            // against the previous available report.
            var allTrend =
                _workItemRepository
                    .GetOverallProgressTrend(
                        projectId,
                        "1900-01-01",
                        endDate)
                    .Where(item =>
                        item.TotalContractValue > 0)
                    .OrderBy(item =>
                        item.ReportDate)
                    .ToList();

            // Reports that actually fall inside the requested period.
            var trend =
                allTrend
                    .Where(item =>
                        item.ReportDate.Date >=
                            parsedStartDate.Date &&
                        item.ReportDate.Date <=
                            parsedEndDate.Date)
                    .ToList();

            if (trend.Count == 0)
            {
                return new ProgressSummary
                {
                    StartDate = startDate,
                    EndDate = endDate,
                    ReportingDays = 0
                };
            }

            // Latest available report before the requested start date.
            var baseline =
                allTrend
                    .Where(item =>
                        item.ReportDate.Date <
                            parsedStartDate.Date)
                    .LastOrDefault();

            var first =
                trend.First();

            var last =
                trend.Last();

            var highest =
                trend
                    .OrderByDescending(item =>
                        item.ProgressPercent)
                    .First();

            var lowest =
                trend
                    .OrderBy(item =>
                        item.ProgressPercent)
                    .First();

            var dailyChanges =
                new List<DailyProgressChange>();

            double? previousProgress =
                baseline?.ProgressPercent;

            foreach (var point in trend)
            {
                double? dailyProgress =
                    previousProgress.HasValue
                        ? point.ProgressPercent -
                          previousProgress.Value
                        : null;

                dailyChanges.Add(
                    new DailyProgressChange
                    {
                        ReportDate =
                            point.ReportDate
                                .ToString("yyyy-MM-dd"),

                        CumulativeProgress =
                            point.ProgressPercent,

                        DailyProgress =
                            dailyProgress
                    });

                previousProgress =
                    point.ProgressPercent;
            }

            double? progressAchievedDuringPeriod =
                baseline is null
                    ? null
                    : last.ProgressPercent -
                      baseline.ProgressPercent;

            return new ProgressSummary
            {
                StartDate =
                    startDate,

                EndDate =
                    endDate,

                ReportingDays =
                    trend.Count,

                BaselineDate =
                    baseline?.ReportDate
                        .ToString("yyyy-MM-dd")
                    ?? string.Empty,

                BaselineCumulativeProgress =
                    baseline?.ProgressPercent,

                FirstRequestedReportDate =
                    first.ReportDate
                        .ToString("yyyy-MM-dd"),

                FirstRequestedReportCumulativeProgress =
                    first.ProgressPercent,

                LastRequestedReportDate =
                    last.ReportDate
                        .ToString("yyyy-MM-dd"),

                LastRequestedReportCumulativeProgress =
                    last.ProgressPercent,

                ProgressAchievedDuringPeriod =
                    progressAchievedDuringPeriod,

                HighestProgress =
                    highest.ProgressPercent,

                HighestProgressDate =
                    highest.ReportDate
                        .ToString("yyyy-MM-dd"),

                LowestProgress =
                    lowest.ProgressPercent,

                LowestProgressDate =
                    lowest.ReportDate
                        .ToString("yyyy-MM-dd"),

                DailyChanges =
                    dailyChanges
            };
        }

        public ProgressChangeExplanation
    GetProgressChangeExplanation(
        string projectId,
        string targetDate)
        {
            if (!DateTime.TryParse(
                    targetDate,
                    out DateTime selectedDate))
            {
                return new ProgressChangeExplanation
                {
                    Found = false
                };
            }

            // Get all progress history up to the target date.
            // We can optimize this query later.
            var trend =
                _workItemRepository
                    .GetOverallProgressTrend(
                        projectId,
                        "1900-01-01",
                        selectedDate.ToString(
                            "yyyy-MM-dd"))
                    .Where(item =>
                        item.TotalContractValue > 0)
                    .OrderBy(item =>
                        item.ReportDate)
                    .ToList();

            var current =
                trend
                    .LastOrDefault(item =>
                        item.ReportDate.Date ==
                        selectedDate.Date);

            if (current is null)
            {
                return new ProgressChangeExplanation
                {
                    Found = false
                };
            }

            var previous =
                trend
                    .Where(item =>
                        item.ReportDate.Date <
                        selectedDate.Date)
                    .LastOrDefault();

            if (previous is null)
            {
                return new ProgressChangeExplanation
                {
                    Found = false
                };
            }

            return new ProgressChangeExplanation
            {
                Found = true,

                PreviousDate =
                    previous.ReportDate
                        .ToString("yyyy-MM-dd"),

                CurrentDate =
                    current.ReportDate
                        .ToString("yyyy-MM-dd"),

                PreviousProgress =
                    previous.ProgressPercent,

                CurrentProgress =
                    current.ProgressPercent,

                ProgressChange =
                    current.ProgressPercent -
                    previous.ProgressPercent,

                PreviousEarnedValue =
                    previous.EarnedValue,

                CurrentEarnedValue =
                    current.EarnedValue,

                EarnedValueChange =
                    current.EarnedValue -
                    previous.EarnedValue,

                PreviousContractValue =
                    previous.TotalContractValue,

                CurrentContractValue =
                    current.TotalContractValue,

                ContractValueChange =
                    current.TotalContractValue -
                    previous.TotalContractValue
            };
        }

        public ProgressChangeExplanation
    GetLargestProgressDrop(
        string projectId,
        string startDate,
        string endDate)
        {
            var trend =
                _workItemRepository
                    .GetOverallProgressTrend(
                        projectId,
                        startDate,
                        endDate)
                    .Where(item =>
                        item.TotalContractValue > 0)
                    .OrderBy(item =>
                        item.ReportDate)
                    .ToList();

            if (trend.Count < 2)
            {
                return new ProgressChangeExplanation
                {
                    Found = false
                };
            }

            OverallProgressPoint? previous =
                null;

            OverallProgressPoint? current =
                null;

            double largestDrop =
                0;

            for (int i = 1;
                 i < trend.Count;
                 i++)
            {
                double change =
                    trend[i].ProgressPercent -
                    trend[i - 1].ProgressPercent;

                if (change < largestDrop)
                {
                    largestDrop =
                        change;

                    previous =
                        trend[i - 1];

                    current =
                        trend[i];
                }
            }

            if (previous is null ||
                current is null)
            {
                return new ProgressChangeExplanation
                {
                    Found = false
                };
            }

            return new ProgressChangeExplanation
            {
                Found = true,

                PreviousDate =
                    previous.ReportDate
                        .ToString("yyyy-MM-dd"),

                CurrentDate =
                    current.ReportDate
                        .ToString("yyyy-MM-dd"),

                PreviousProgress =
                    previous.ProgressPercent,

                CurrentProgress =
                    current.ProgressPercent,

                ProgressChange =
                    current.ProgressPercent -
                    previous.ProgressPercent,

                PreviousEarnedValue =
                    previous.EarnedValue,

                CurrentEarnedValue =
                    current.EarnedValue,

                EarnedValueChange =
                    current.EarnedValue -
                    previous.EarnedValue,

                PreviousContractValue =
                    previous.TotalContractValue,

                CurrentContractValue =
                    current.TotalContractValue,

                ContractValueChange =
                    current.TotalContractValue -
                    previous.TotalContractValue,

                Drivers =
    _workItemRepository
        .GetProgressChangeDrivers(
            projectId,
            previous.ReportDate
                .ToString("yyyy-MM-dd"),
            current.ReportDate
                .ToString("yyyy-MM-dd"))
            };
        }

        public FinancialSummary GetFinancialSummary(
    string projectId,
    string startDate,
    string endDate)
        {
            var items =
                _workItemRepository
                    .GetPeriodFinancialProgress(
                        projectId,
                        startDate,
                        endDate)
                    .ToList();

            double revenue =
                items.Sum(
                    item => item.PeriodRevenue);

            double budgetCost =
                items.Sum(
                    item => item.PeriodBudgetCost);

            double margin =
                revenue - budgetCost;

            var highestRevenueItem =
                items
                    .Where(item =>
                        item.PeriodRevenue > 0)
                    .OrderByDescending(item =>
                        item.PeriodRevenue)
                    .FirstOrDefault();

            return new FinancialSummary
            {
                StartDate =
                    startDate,

                EndDate =
                    endDate,

                Revenue =
                    revenue,

                BudgetCost =
                    budgetCost,

                Margin =
                    margin,

                MarginPercent =
                    revenue <= 0
                        ? 0
                        : margin / revenue * 100,

                WorkItemCount =
                    items.Count,

                MissingRateCount =
                    items.Count(
                        item => !item.HasRate),

                NegativeProgressCount =
                    items.Count(
                        item =>
                            item.PeriodQuantity < 0),

                HighestRevenueActivity =
                    highestRevenueItem is null
                        ? string.Empty
                        : $"{highestRevenueItem.Area} — " +
                          $"{highestRevenueItem.Activity}",

                HighestActivityRevenue =
                    highestRevenueItem
                        ?.PeriodRevenue
                    ?? 0
            };
        }

        public ProjectStatusSummary GetProjectStatus(
    string projectId)
        {
            AvailableReportRange range =
                _dailyReportRepository
                    .GetAvailableReportRange(
                        projectId);

            LatestReportInfo latest =
                _dailyReportRepository
                    .GetLatestReport(
                        projectId);

            if (!range.Found ||
                !latest.Found ||
                string.IsNullOrWhiteSpace(
                    range.EarliestDate) ||
                string.IsNullOrWhiteSpace(
                    range.LatestDate))
            {
                return new ProjectStatusSummary
                {
                    Found = false
                };
            }

            // Use the complete imported range for the
            // available-range figures.
            ProjectPeriodSummary availableRangeSummary =
                GetPeriodSummary(
                    projectId,
                    range.EarliestDate,
                    range.LatestDate);

            // Values that specifically belong to the latest
            // reporting day.
            PersonnelPeriodStatistics latestPersonnel =
                _dailyReportRepository
                    .GetPersonnelPeriodStatistics(
                        projectId,
                        latest.ReportDate,
                        latest.ReportDate);

            ProjectFuelSummary latestFuel =
                GetFuelSummary(
                    projectId,
                    latest.ReportDate,
                    latest.ReportDate);

            return new ProjectStatusSummary
            {
                Found =
                    true,

                EarliestReportDate =
                    range.EarliestDate,

                LatestReportDate =
                    latest.ReportDate,

                LatestReportNumber =
                    latest.ReportNumber,

                ReportCount =
                    range.ReportCount,

                CurrentProgress =
                    availableRangeSummary.EndingProgress,

                ProgressChangeAcrossAvailableReports =
                    availableRangeSummary.ProgressChange,

                CurrentPersonnel =
                    latestPersonnel.ReportCount > 0
                        ? latestPersonnel.AveragePersonnel
                        : 0,

                LatestFuelUsage =
                    latestFuel.TotalUsage,

                LatestFuelCost =
                    latestFuel.TotalCost,

                AvailableRangeFuelUsage =
                    availableRangeSummary.TotalFuelUsage,

                AvailableRangeFuelCost =
                    availableRangeSummary.TotalFuelCost,

                AvailableRangeRevenue =
                    availableRangeSummary.Revenue,

                AvailableRangeBudgetCost =
                    availableRangeSummary.BudgetCost,

                AvailableRangeMargin =
                    availableRangeSummary.Margin,

                MissingRateCount =
                    availableRangeSummary.MissingRateCount,

                MissingFuelMappings =
                    availableRangeSummary.MissingFuelMappings,

                MissingFuelPrices =
                    availableRangeSummary.MissingFuelPrices
            };
        }

        public PersonnelSummary GetPersonnelSummary(
    string projectId,
    string startDate,
    string endDate)
        {
            var statistics =
                _dailyReportRepository
                    .GetPersonnelPeriodStatistics(
                        projectId,
                        startDate,
                        endDate);

            return new PersonnelSummary
            {
                StartDate =
                    startDate,

                EndDate =
                    endDate,

                ReportCount =
                    statistics.ReportCount,

                AveragePersonnel =
                    statistics.AveragePersonnel,

                MaximumPersonnel =
                    statistics.MaximumPersonnel,

                MinimumPersonnel =
                    statistics.MinimumPersonnel
            };
        }
    }
}