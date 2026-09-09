using Project_Manager.Desktop.Models;
using Project_Manager.Desktop.Services;
using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Project_Manager.Desktop
{
    public partial class MainWindow
    {
        public ObservableCollection<AiChatMessage>
            AiMessages
        { get; } = new();

        private CancellationTokenSource?
            _aiCancellationTokenSource;

        private readonly ProjectConversationContext
    _projectConversationContext =
        new();

        private void InitializeAiChat()
        {
            if (AiMessages.Count > 0)
            {
                return;
            }

            AiMessages.Add(
                new AiChatMessage
                {
                    IsUser = false,

                    Text =
                        "Hello. I am the local project assistant. " +
                        "The connection to qwen3:8b is working. " +
                        "I can answer supported read-only project-data questions."
                });
        }

        private async void AskAiButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string question =
                AiQuestionTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(question))
            {
                return;
            }

            _aiCancellationTokenSource?.Cancel();
            _aiCancellationTokenSource?.Dispose();

            _aiCancellationTokenSource =
                new CancellationTokenSource();

            CancellationToken cancellationToken =
                _aiCancellationTokenSource.Token;

            AiMessages.Add(
                new AiChatMessage
                {
                    IsUser = true,
                    Text = question,
                    Timestamp = DateTime.Now
                });

            AiQuestionTextBox.Clear();

            var assistantMessage =
                new AiChatMessage
                {
                    IsUser = false,
                    Text = string.Empty,
                    Timestamp = DateTime.Now
                };

            AiMessages.Add(
                assistantMessage);

            ScrollAiChatToBottom(
                assistantMessage);

            SetAiBusyState(
                isBusy: true);

            AiConnectionStatusTextBlock.Text =
                "Generating";

            AiRequestStatusTextBlock.Text =
                $"Generating with " +
                $"{_ollamaAiChatService.ModelName}…";

            try
            {
                // TEMPORARY:
                // Questions beginning with "/agent" are handled
                // by the new multi-tool agent.
                //
                // All ordinary questions still use the existing
                // router below.
                if (question.StartsWith(
                        "/agent ",
                        StringComparison.OrdinalIgnoreCase))
                {
                    string agentQuestion =
                        question.Substring(
                            "/agent ".Length)
                        .Trim();

                    if (string.IsNullOrWhiteSpace(
                            agentQuestion))
                    {
                        assistantMessage.Text =
                            "Please enter a question after /agent.";

                        AiConnectionStatusTextBlock.Text =
                            "Waiting";

                        AiRequestStatusTextBlock.Text =
                            "No agent question was provided.";

                        return;
                    }

                    AiRequestStatusTextBlock.Text =
                        $"Testing new agent with " +
                        $"{_projectAgentService.ModelName}…";

                    string answer =
                        await _projectAgentService
                            .AnswerAsync(
                                agentQuestion,
                                cancellationToken);

                    assistantMessage.Text =
                        answer;

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Agent ready";

                    AiRequestStatusTextBlock.Text =
                        "New agent response completed.";

                    return;
                }

                AiRequestStatusTextBlock.Text =
                    "Understanding the question…";

                ProjectQuestionRoute route =
                    await _projectQuestionRouterService
                        .RouteAsync(
                            question,
                            _projectConversationContext);

                // The router found that the question needs
                // additional date or filter information.
                if (route.NeedsClarification)
                {
                    assistantMessage.Text =
                        string.IsNullOrWhiteSpace(
                            route.ClarificationQuestion)
                            ? "Which reporting date or date range should I use?"
                            : route.ClarificationQuestion;

                    AiConnectionStatusTextBlock.Text =
                        "Waiting";

                    AiRequestStatusTextBlock.Text =
                        "More information is required.";

                    SavePendingConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    return;
                }

                if (route.Domain == "project" &&
                    route.Operation == "latest")
                {
                    LatestReportInfo latest =
                        _projectDataToolService
                            .GetLatestReport(
                                DatabaseService.DefaultProjectId);

                    if (!latest.Found)
                    {
                        assistantMessage.Text =
                            "I couldn't find any imported daily reports " +
                            "for this project.";
                    }
                    else
                    {
                        assistantMessage.Text =
                            $"The latest imported daily report is dated " +
                            $"{latest.ReportDate}.";

                        if (!string.IsNullOrWhiteSpace(
                                latest.ReportNumber))
                        {
                            assistantMessage.Text +=
                                $"\nReport No.: " +
                                $"{latest.ReportNumber}";
                        }
                    }

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Latest report retrieved.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                if (route.Domain == "project" &&
    route.Operation == "range")
                {
                    AvailableReportRange range =
                        _projectDataToolService
                            .GetAvailableReportRange(
                                DatabaseService.DefaultProjectId);

                    if (!range.Found)
                    {
                        assistantMessage.Text =
                            "I couldn't find any imported reports " +
                            "for this project.";
                    }
                    else
                    {
                        assistantMessage.Text =
                            $"The available project reports cover " +
                            $"{range.EarliestDate} to " +
                            $"{range.LatestDate}.\n\n" +
                            $"Total imported daily reports: " +
                            $"{range.ReportCount}.";
                    }

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Available report range retrieved.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                if (route.Domain == "project" &&
                    route.Operation == "status")
                {
                    ProjectStatusSummary status =
                        _projectDataToolService
                            .GetProjectStatus(
                                DatabaseService.DefaultProjectId);

                    assistantMessage.Text =
                        BuildProjectStatusAnswer(
                            status);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Current project status retrieved.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                if (route.Domain == "project" &&
    route.Operation == "summary")
                {
                    ProjectPeriodSummary summary =
                        _projectDataToolService
                            .GetPeriodSummary(
                                DatabaseService.DefaultProjectId,
                                route.StartDate,
                                route.EndDate);

                    assistantMessage.Text =
                        BuildPeriodSummaryAnswer(
                            summary);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Project data retrieved successfully.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                if (route.Domain == "fuel" &&
    route.Operation == "summary")
                {
                    ProjectFuelSummary summary =
                        _projectDataToolService
                            .GetFuelSummary(
                                DatabaseService.DefaultProjectId,
                                route.StartDate,
                                route.EndDate,
                                route.FuelType);

                    assistantMessage.Text =
                        BuildFuelSummaryAnswer(
                            summary);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Fuel data retrieved successfully.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                if (route.Domain == "progress" &&
    route.Operation == "summary")
                {
                    ProgressSummary summary =
                        _projectDataToolService
                            .GetProgressSummary(
                                DatabaseService.DefaultProjectId,
                                route.StartDate,
                                route.EndDate);

                    assistantMessage.Text =
                        BuildProgressSummaryAnswer(
                            summary);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Progress data retrieved successfully.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                if (route.Domain == "progress" &&
    route.Operation == "explain_change")
                {
                    ProgressChangeExplanation result;

                    if (!string.IsNullOrWhiteSpace(
                            route.TargetDate))
                    {
                        // User asked about one specific report date.
                        result =
                            _projectDataToolService
                                .GetProgressChangeExplanation(
                                    DatabaseService.DefaultProjectId,
                                    route.TargetDate);
                    }
                    else
                    {
                        // User asked why progress dropped during a period.
                        result =
                            _projectDataToolService
                                .GetLargestProgressDrop(
                                    DatabaseService.DefaultProjectId,
                                    route.StartDate,
                                    route.EndDate);
                    }

                    assistantMessage.Text =
                        BuildProgressChangeAnswer(
                            result);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Progress change investigated.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                if (route.Domain == "financial" &&
    route.Operation == "summary")
                {
                    FinancialSummary summary =
                        _projectDataToolService
                            .GetFinancialSummary(
                                DatabaseService.DefaultProjectId,
                                route.StartDate,
                                route.EndDate);

                    assistantMessage.Text =
                        BuildFinancialSummaryAnswer(
                            summary);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Financial data retrieved successfully.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                if (route.Domain == "personnel" &&
    route.Operation == "summary")
                {
                    PersonnelSummary summary =
                        _projectDataToolService
                            .GetPersonnelSummary(
                                DatabaseService.DefaultProjectId,
                                route.StartDate,
                                route.EndDate);

                    assistantMessage.Text =
                        BuildPersonnelSummaryAnswer(
                            summary);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Database ready";

                    AiRequestStatusTextBlock.Text =
                        "Personnel data retrieved successfully.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                // Fallback
                // Project-data route detected, but no read-only
                // capability has been connected for it yet.
                if (route.Operation != "chat")
                {
                    assistantMessage.Text =
                        BuildRoutePreview(route);

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Route detected";

                    AiRequestStatusTextBlock.Text =
                        $"Detected: {route.Domain} / {route.Operation}.";

                    SaveSuccessfulConversationTurn(
                        route,
                        question,
                        assistantMessage.Text);

                    return;
                }

                // Ordinary conversation continues to use
                // the streaming chat service. Use the planner's
                // standalone interpretation so follow-ups such as
                // "Why is it different?" keep their meaning.
                bool receivedText =
                    false;

                string chatQuestion =
                    string.IsNullOrWhiteSpace(
                        route.ResolvedQuestion)
                        ? question
                        : route.ResolvedQuestion;

                AiRequestStatusTextBlock.Text =
                    $"Generating with " +
                    $"{_ollamaAiChatService.ModelName}…";

                await foreach (
                    string text
                    in _ollamaAiChatService
                        .StreamAnswerAsync(
                            chatQuestion,
                            _projectConversationContext,
                            cancellationToken))
                {
                    receivedText =
                        true;

                    assistantMessage.Text +=
                        text;

                    ScrollAiChatToBottom(
                        assistantMessage);

                    AiConnectionStatusTextBlock.Text =
                        "Generating";
                }

                if (!receivedText)
                {
                    assistantMessage.Text =
                        "The model returned an empty response.";
                }

                AiConnectionStatusTextBlock.Text =
                    "Connected";

                AiRequestStatusTextBlock.Text =
                    "Response completed.";

                SaveSuccessfulConversationTurn(
                    route,
                    question,
                    assistantMessage.Text);
            }
            catch (OperationCanceledException)
            {
                if (string.IsNullOrWhiteSpace(
                        assistantMessage.Text))
                {
                    assistantMessage.Text =
                        "Request cancelled.";
                }

                AiConnectionStatusTextBlock.Text =
                    "Cancelled";

                AiRequestStatusTextBlock.Text =
                    "The request was cancelled.";
            }
            catch (Exception ex)
            {
                assistantMessage.Text =
                    "I could not connect to the local model.\n\n" +
                    ex.Message;

                AiConnectionStatusTextBlock.Text =
                    "Connection failed";

                AiRequestStatusTextBlock.Text =
                    "Check that Ollama is running.";
            }
            finally
            {
                SetAiBusyState(
                    isBusy: false);

                _aiCancellationTokenSource?.Dispose();
                _aiCancellationTokenSource =
                    null;

                AiQuestionTextBox.Focus();
            }
        }

        private void CancelAiButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            _aiCancellationTokenSource?.Cancel();
        }

        private void ClearAiChatButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_aiCancellationTokenSource is not null)
            {
                return;
            }

            AiMessages.Clear();

            InitializeAiChat();

            AiRequestStatusTextBlock.Text =
                "Chat cleared.";

            ScrollAiChatToBottom(
                AiMessages[0]);

            _projectConversationContext.Clear();
            _projectAgentService.ClearConversationHistory();
        }

        private void AiQuestionTextBox_PreviewKeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
            {
                return;
            }

            if ((Keyboard.Modifiers &
                 ModifierKeys.Shift) ==
                ModifierKeys.Shift)
            {
                return;
            }

            e.Handled = true;

            if (AskAiButton.IsEnabled)
            {
                AskAiButton_Click(
                    AskAiButton,
                    new RoutedEventArgs());
            }
        }

        private void SetAiBusyState(
            bool isBusy)
        {
            AskAiButton.IsEnabled =
                !isBusy;

            CancelAiButton.IsEnabled =
                isBusy;

            ClearAiChatButton.IsEnabled =
                !isBusy;

            AiQuestionTextBox.IsEnabled =
                !isBusy;
        }

        private void ScrollAiChatToBottom(
    AiChatMessage message)
        {
            AiConversationListBox.UpdateLayout();

            AiConversationListBox.ScrollIntoView(
                message);

            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    ScrollViewer? scrollViewer =
                        FindVisualChild<ScrollViewer>(
                            AiConversationListBox);

                    scrollViewer?.ScrollToEnd();
                }),
                System.Windows.Threading
                    .DispatcherPriority.Background);
        }

        private static string BuildRoutePreview(
    ProjectQuestionRoute route)
        {
            string startDate =
                string.IsNullOrWhiteSpace(
                    route.StartDate)
                    ? "Not specified"
                    : route.StartDate;

            string endDate =
                string.IsNullOrWhiteSpace(
                    route.EndDate)
                    ? "Not specified"
                    : route.EndDate;

            string targetDate =
                string.IsNullOrWhiteSpace(
                    route.TargetDate)
                    ? "Not specified"
                    : route.TargetDate;

            string equipment =
                string.IsNullOrWhiteSpace(
                    route.EquipmentName)
                    ? "All equipment"
                    : route.EquipmentName;

            string fuelType =
                string.IsNullOrWhiteSpace(
                    route.FuelType)
                    ? "All fuel types"
                    : route.FuelType;

            string activity =
                string.IsNullOrWhiteSpace(
                    route.Activity)
                    ? "All activities"
                    : route.Activity;

            return
                "Project-data request detected.\n\n" +

                $"Domain: {route.Domain}\n" +
                $"Operation: {route.Operation}\n\n" +

                $"Start date: {startDate}\n" +
                $"End date: {endDate}\n" +
                $"Target date: {targetDate}\n\n" +

                $"Equipment: {equipment}\n" +
                $"Fuel type: {fuelType}\n" +
                $"Activity: {activity}\n\n" +

                "This read-only capability has not " +
                "been connected yet.";
        }

        private static string BuildFuelSummaryAnswer(
    ProjectFuelSummary summary)
        {
            string answer =
                $"Fuel summary\n\n" +
                $"Reporting period: " +
                $"{summary.StartDate} to " +
                $"{summary.EndDate}\n\n" +
                $"Fuel type: {summary.FuelType}\n" +
                $"Total usage: " +
                $"{summary.TotalUsage:N2} L\n" +
                $"Total cost: " +
                $"SGD {summary.TotalCost:N2}";

            if (!string.IsNullOrWhiteSpace(
                    summary.HighestConsumptionEquipment))
            {
                answer +=
                    $"\nHighest-consuming equipment: " +
                    $"{summary.HighestConsumptionEquipment} " +
                    $"({summary.HighestEquipmentUsage:N2} L)";
            }

            if (summary.MissingMappingRecords > 0 ||
                summary.MissingPriceRecords > 0)
            {
                answer +=
                    "\n\nData warnings:" +
                    $"\nMissing equipment mappings: " +
                    $"{summary.MissingMappingRecords}" +
                    $"\nMissing fuel prices: " +
                    $"{summary.MissingPriceRecords}";
            }

            return answer;
        }

        private static string BuildProjectStatusAnswer(
    ProjectStatusSummary status)
        {
            if (!status.Found)
            {
                return
                    "I couldn't find enough imported project data " +
                    "to build the current project status.";
            }

            string currentProgress =
                status.CurrentProgress.HasValue
                    ? $"{status.CurrentProgress.Value:N2}%"
                    : "Unavailable";

            string progressChange =
                status.ProgressChangeAcrossAvailableReports.HasValue
                    ? $"{status.ProgressChangeAcrossAvailableReports.Value:+0.00;-0.00;0.00} " +
                      "percentage points"
                    : "Unavailable";

            string answer =
                $"Current project status\n\n" +

                $"Latest report: {status.LatestReportDate}";

            if (!string.IsNullOrWhiteSpace(
                    status.LatestReportNumber))
            {
                answer +=
                    $" (Report No. {status.LatestReportNumber})";
            }

            answer +=
                $"\nAvailable report range: " +
                $"{status.EarliestReportDate} to " +
                $"{status.LatestReportDate}\n" +

                $"Imported daily reports: " +
                $"{status.ReportCount}\n\n" +

                $"Current overall progress: " +
                $"{currentProgress}\n" +

                $"Progress change across available reports: " +
                $"{progressChange}\n" +

                $"Personnel on latest reporting day: " +
                $"{status.CurrentPersonnel:N0}\n\n" +

                $"Latest-day fuel usage: " +
                $"{status.LatestFuelUsage:N2} L\n" +

                $"Latest-day fuel cost: " +
                $"SGD {status.LatestFuelCost:N2}\n\n" +

                $"Fuel usage across available reports: " +
                $"{status.AvailableRangeFuelUsage:N2} L\n" +

                $"Fuel cost across available reports: " +
                $"SGD {status.AvailableRangeFuelCost:N2}\n\n" +

                $"Earned revenue across available reports: " +
                $"SGD {status.AvailableRangeRevenue:N2}\n" +

                $"Budgeted cost across available reports: " +
                $"SGD {status.AvailableRangeBudgetCost:N2}\n" +

                $"Budgeted margin across available reports: " +
                $"SGD {status.AvailableRangeMargin:N2}";

            if (status.HasDataWarnings)
            {
                answer +=
                    $"\n\nData warnings:\n" +
                    $"Missing work-item rates: " +
                    $"{status.MissingRateCount}\n" +

                    $"Missing equipment fuel mappings: " +
                    $"{status.MissingFuelMappings}\n" +

                    $"Fuel records without applicable prices: " +
                    $"{status.MissingFuelPrices}";
            }
            else
            {
                answer +=
                    "\n\nData quality: no missing rates, " +
                    "fuel mappings, or fuel prices were detected.";
            }

            return answer;
        }

        private static string BuildPeriodSummaryAnswer(
    ProjectPeriodSummary summary)
        {
            string progressText =
                summary.EndingProgress.HasValue
                    ? $"{summary.EndingProgress.Value:N2}%"
                    : "Unavailable";

            string changeText =
                summary.ProgressChange.HasValue
                    ? $"{summary.ProgressChange.Value:+0.00;-0.00;0.00} percentage points"
                    : "Unavailable";

            return
                $"Project period summary\n\n" +

                $"Reporting period: " +
                $"{summary.StartDate} to " +
                $"{summary.EndDate}\n" +

                $"Daily reports: " +
                $"{summary.ReportCount}\n\n" +

                $"Ending progress: " +
                $"{progressText}\n" +

                $"Progress change: " +
                $"{changeText}\n\n" +

                $"Fuel usage: " +
                $"{summary.TotalFuelUsage:N2} L\n" +

                $"Fuel cost: " +
                $"SGD {summary.TotalFuelCost:N2}\n\n" +

                $"Average personnel: " +
                $"{summary.AveragePersonnel:N2}\n" +

                $"Highest personnel: " +
                $"{summary.MaximumPersonnel:N0}\n" +

                $"Lowest personnel: " +
                $"{summary.MinimumPersonnel:N0}\n\n" +

                $"Revenue: " +
                $"SGD {summary.Revenue:N2}\n" +

                $"Budget cost: " +
                $"SGD {summary.BudgetCost:N2}\n" +

                $"Budgeted margin: " +
                $"SGD {summary.Margin:N2}\n\n" +

                $"Missing work rates: " +
                $"{summary.MissingRateCount}\n" +

                $"Missing fuel mappings: " +
                $"{summary.MissingFuelMappings}\n" +

                $"Missing fuel prices: " +
                $"{summary.MissingFuelPrices}";
        }

        private static T? FindVisualChild<T>(
    DependencyObject parent)
    where T : DependencyObject
        {
            int childCount =
                VisualTreeHelper.GetChildrenCount(
                    parent);

            for (int i = 0;
                 i < childCount;
                 i++)
            {
                DependencyObject child =
                    VisualTreeHelper.GetChild(
                        parent,
                        i);

                if (child is T result)
                {
                    return result;
                }

                T? descendant =
                    FindVisualChild<T>(
                        child);

                if (descendant is not null)
                {
                    return descendant;
                }
            }

            return null;
        }

        private static string BuildProgressSummaryAnswer(
    ProgressSummary summary)
        {
            if (!summary.LastRequestedReportCumulativeProgress.HasValue)
            {
                return
                    $"No valid progress data was found " +
                    $"between {summary.StartDate} and " +
                    $"{summary.EndDate}.";
            }

            string baselineText =
                summary.BaselineCumulativeProgress.HasValue
                    ? $"{summary.BaselineCumulativeProgress.Value:N2}%"
                    : "Unavailable";

            string periodProgressText =
                summary.ProgressAchievedDuringPeriod.HasValue
                    ? $"{summary.ProgressAchievedDuringPeriod.Value:+0.00;-0.00;0.00} percentage points"
                    : "Unavailable";

            string answer =
                $"Progress summary\n\n" +

                $"Reporting period: " +
                $"{summary.StartDate} to " +
                $"{summary.EndDate}\n" +

                $"Reporting days: " +
                $"{summary.ReportingDays}\n\n";

            if (!string.IsNullOrWhiteSpace(
                    summary.BaselineDate))
            {
                answer +=
                    $"Baseline report: " +
                    $"{summary.BaselineDate}\n" +

                    $"Baseline cumulative progress: " +
                    $"{baselineText}\n\n";
            }

            answer +=
                $"First requested report: " +
                $"{summary.FirstRequestedReportDate}\n" +

                $"Cumulative progress on first requested report: " +
                $"{summary.FirstRequestedReportCumulativeProgress:N2}%\n\n" +

                $"Last requested report: " +
                $"{summary.LastRequestedReportDate}\n" +

                $"Cumulative progress on last requested report: " +
                $"{summary.LastRequestedReportCumulativeProgress:N2}%\n\n" +

                $"Progress achieved during requested period: " +
                $"{periodProgressText}\n\n" +

                $"Highest cumulative progress: " +
                $"{summary.HighestProgress:N2}% " +
                $"on {summary.HighestProgressDate}\n" +

                $"Lowest cumulative progress: " +
                $"{summary.LowestProgress:N2}% " +
                $"on {summary.LowestProgressDate}";

            return answer;
        }

        private static string BuildProgressChangeAnswer(
    ProgressChangeExplanation result)
        {
            if (!result.Found)
            {
                return
                    "I couldn't find enough progress data " +
                    "to investigate this change.";
            }

            string answer =
                $"Progress change analysis\n\n" +

                $"Compared reports: " +
                $"{result.PreviousDate} → " +
                $"{result.CurrentDate}\n\n" +

                $"Overall progress: " +
                $"{result.PreviousProgress:N2}% → " +
                $"{result.CurrentProgress:N2}%\n" +

                $"Change: " +
                $"{result.ProgressChange:+0.00;-0.00;0.00} " +
                $"percentage points\n\n";

            if (result.ProgressChange < 0 &&
                result.ContractValueChange > 0 &&
                result.EarnedValueChange >= 0)
            {
                answer +=
                    "The project did not lose completed work. " +
                    "Recorded earned value increased, but the " +
                    "planned project scope increased by a larger amount.\n\n";
            }
            else if (result.ProgressChange < 0 &&
                     result.EarnedValueChange < 0)
            {
                answer +=
                    "Recorded completed work also decreased, " +
                    "which suggests that at least some previously " +
                    "reported quantities were revised or corrected.\n\n";
            }

            var scopeChanges =
                result.Drivers
                    .Where(item =>
                        Math.Abs(
                            item.PlannedChange) >
                        0.000001)
                    .OrderByDescending(item =>
                        Math.Abs(
                            item.PlannedChange))
                    .Take(5)
                    .ToList();

            if (scopeChanges.Count > 0)
            {
                answer +=
                    "Main scope changes:\n";

                foreach (var item in scopeChanges)
                {
                    string description =
                        item.Activity;

                    if (!string.IsNullOrWhiteSpace(
                            item.Area))
                    {
                        description =
                            $"{item.Area} — " +
                            $"{description}";
                    }

                    if (!string.IsNullOrWhiteSpace(
                            item.TargetLocation))
                    {
                        description +=
                            $" ({item.TargetLocation})";
                    }

                    string changeType =
                        item.IsNewScope
                            ? "New scope"
                            : item.IsRemovedScope
                                ? "Removed scope"
                                : item.PlannedChange > 0
                                    ? "Expanded scope"
                                    : "Reduced scope";

                    answer +=
                        $"\n• {changeType}: " +
                        $"{description}\n" +
                        $"  Planned quantity: " +
                        $"{item.PreviousPlanned:N2} → " +
                        $"{item.CurrentPlanned:N2} " +
                        $"({item.PlannedChange:+#,##0.00;-#,##0.00;0.00})";
                }

                answer += "\n\n";
            }

            var actualChanges =
                result.Drivers
                    .Where(item =>
                        Math.Abs(
                            item.ActualChange) >
                        0.000001)
                    .OrderByDescending(item =>
                        Math.Abs(
                            item.ActualChange))
                    .Take(5)
                    .ToList();

            if (actualChanges.Count > 0)
            {
                answer +=
                    "Main recorded work changes:\n";

                foreach (var item in actualChanges)
                {
                    string description =
                        item.Activity;

                    if (!string.IsNullOrWhiteSpace(
                            item.Area))
                    {
                        description =
                            $"{item.Area} — " +
                            $"{description}";
                    }

                    answer +=
                        $"\n• {description}: " +
                        $"{item.PreviousActual:N2} → " +
                        $"{item.CurrentActual:N2} " +
                        $"({item.ActualChange:+#,##0.00;-#,##0.00;0.00})";
                }

                answer += "\n\n";
            }

            answer +=
                $"Weighted earned value change: " +
                $"SGD {result.EarnedValueChange:+#,##0.00;-#,##0.00;0.00}\n" +

                $"Weighted project scope change: " +
                $"SGD {result.ContractValueChange:+#,##0.00;-#,##0.00;0.00}";

            return answer;
        }

        private static string BuildFinancialSummaryAnswer(
    FinancialSummary summary)
        {
            string answer =
                $"Financial summary\n\n" +

                $"Reporting period: " +
                $"{summary.StartDate} to " +
                $"{summary.EndDate}\n\n" +

                $"Earned revenue: " +
                $"SGD {summary.Revenue:N2}\n" +

                $"Budgeted cost: " +
                $"SGD {summary.BudgetCost:N2}\n" +

                $"Budgeted margin: " +
                $"SGD {summary.Margin:N2}\n" +

                $"Margin ratio: " +
                $"{summary.MarginPercent:N2}%\n\n" +

                $"Work items evaluated: " +
                $"{summary.WorkItemCount}\n" +

                $"Items without rates: " +
                $"{summary.MissingRateCount}\n" +

                $"Negative progress items: " +
                $"{summary.NegativeProgressCount}";

            if (!string.IsNullOrWhiteSpace(
                    summary.HighestRevenueActivity))
            {
                answer +=
                    $"\n\nHighest revenue activity:\n" +
                    $"{summary.HighestRevenueActivity}\n" +
                    $"SGD {summary.HighestActivityRevenue:N2}";
            }

            if (summary.MissingRateCount > 0)
            {
                answer +=
                    "\n\nWarning: some work items do not have " +
                    "assigned rates, so the financial totals may " +
                    "be incomplete.";
            }

            return answer;
        }

        private static string BuildPersonnelSummaryAnswer(
    PersonnelSummary summary)
        {
            if (summary.ReportCount <= 0)
            {
                return
                    $"No personnel data was found between " +
                    $"{summary.StartDate} and " +
                    $"{summary.EndDate}.";
            }

            return
                $"Personnel summary\n\n" +

                $"Reporting period: " +
                $"{summary.StartDate} to " +
                $"{summary.EndDate}\n" +

                $"Reports included: " +
                $"{summary.ReportCount}\n\n" +

                $"Average personnel: " +
                $"{summary.AveragePersonnel:N2}\n" +

                $"Highest personnel: " +
                $"{summary.MaximumPersonnel:N0}\n" +

                $"Lowest personnel: " +
                $"{summary.MinimumPersonnel:N0}";
        }

        private void SaveSuccessfulConversationTurn(
            ProjectQuestionRoute route,
            string userQuestion,
            string assistantAnswer)
        {
            _projectConversationContext.LastUserQuestion =
                userQuestion;

            _projectConversationContext.LastResolvedQuestion =
                string.IsNullOrWhiteSpace(
                    route.ResolvedQuestion)
                    ? userQuestion
                    : route.ResolvedQuestion;

            _projectConversationContext.LastAssistantAnswer =
                assistantAnswer;

            _projectConversationContext.HasPendingClarification =
                false;

            _projectConversationContext.PendingClarificationQuestion =
                string.Empty;

            if (route.Operation == "chat" ||
                route.Domain == "general" ||
                route.Domain == "unknown")
            {
                return;
            }

            _projectConversationContext.LastDomain =
                route.Domain;

            _projectConversationContext.LastOperation =
                route.Operation;

            _projectConversationContext.StartDate =
                route.StartDate;

            _projectConversationContext.EndDate =
                route.EndDate;

            _projectConversationContext.TargetDate =
                route.TargetDate;

            _projectConversationContext.SecondStartDate =
                route.SecondStartDate;

            _projectConversationContext.SecondEndDate =
                route.SecondEndDate;

            _projectConversationContext.EquipmentName =
                route.EquipmentName;

            _projectConversationContext.FuelType =
                route.FuelType;

            _projectConversationContext.Activity =
                route.Activity;
        }

        private void SavePendingConversationTurn(
            ProjectQuestionRoute route,
            string userQuestion,
            string assistantAnswer)
        {
            _projectConversationContext.LastUserQuestion =
                userQuestion;

            _projectConversationContext.LastResolvedQuestion =
                string.IsNullOrWhiteSpace(
                    route.ResolvedQuestion)
                    ? userQuestion
                    : route.ResolvedQuestion;

            _projectConversationContext.LastAssistantAnswer =
                assistantAnswer;

            _projectConversationContext.HasPendingClarification =
                true;

            _projectConversationContext.PendingClarificationQuestion =
                assistantAnswer;

            if (route.Domain != "general" &&
                route.Domain != "unknown")
            {
                _projectConversationContext.LastDomain =
                    route.Domain;

                _projectConversationContext.LastOperation =
                    route.Operation;
            }

            _projectConversationContext.StartDate =
                route.StartDate;

            _projectConversationContext.EndDate =
                route.EndDate;

            _projectConversationContext.TargetDate =
                route.TargetDate;

            _projectConversationContext.SecondStartDate =
                route.SecondStartDate;

            _projectConversationContext.SecondEndDate =
                route.SecondEndDate;

            _projectConversationContext.EquipmentName =
                route.EquipmentName;

            _projectConversationContext.FuelType =
                route.FuelType;

            _projectConversationContext.Activity =
                route.Activity;
        }
    }
}