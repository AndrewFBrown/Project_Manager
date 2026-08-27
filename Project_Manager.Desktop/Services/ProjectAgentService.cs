using Microsoft.Extensions.AI;
using OllamaSharp;
using Project_Manager.Desktop.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Services
{
    /// <summary>
    /// AI agent responsible for deciding which project-data
    /// tools are required to answer a user's question.
    ///
    /// This service does not access repositories directly.
    /// All project-data access goes through ProjectToolCatalog.
    /// </summary>
    public sealed class ProjectAgentService
    {
        private readonly IChatClient _chatClient;
        private readonly ProjectToolCatalog _toolCatalog;
        private readonly ProjectAgentEvaluator _evaluator;

        public string ModelName { get; }

        public ProjectAgentService(
            string endpoint,
            string modelName,
            ProjectToolCatalog toolCatalog)
        {
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                throw new ArgumentException(
                    "The Ollama endpoint is required.",
                    nameof(endpoint));
            }

            if (string.IsNullOrWhiteSpace(modelName))
            {
                throw new ArgumentException(
                    "The model name is required.",
                    nameof(modelName));
            }

            _toolCatalog =
                toolCatalog ??
                throw new ArgumentNullException(
                    nameof(toolCatalog));

            _evaluator =
                new ProjectAgentEvaluator();

            ModelName = modelName;

            IChatClient ollamaClient =
                new OllamaApiClient(
                    new Uri(endpoint),
                    modelName);

            _chatClient =
                new ChatClientBuilder(
                    ollamaClient)
                    .UseFunctionInvocation()
                    .Build();
        }

        /// <summary>
        /// Answers a question using zero, one, or multiple
        /// project-data tools as required.
        /// </summary>
        public async Task<string> AnswerAsync(
            string question,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                throw new ArgumentException(
                    "The question cannot be empty.",
                    nameof(question));
            }

            var evidence =
            new ProjectAgentEvidence
            {
                UserQuestion =
                    question.Trim()
            };

            ChatOptions options =
                CreateChatOptions(
                    evidence);

            List<ChatMessage> messages =
            [
                new ChatMessage(
                    ChatRole.System,
                    """
                    You are the local AI assistant inside a
                    construction project reporting application.

                    You have access to read-only project-data tools.

                    TOOL USAGE RULES

                    1. Never invent project facts.

                    2. Any factual statement about project reports,
                       progress, fuel usage, quantities, dates or
                       project status must be supported by tool data.

                    3. General conversation does not require tools.

                    4. A question may require zero, one, or multiple
                       tools.

                    5. If the user asks about multiple subjects,
                       use every tool required to answer all parts
                       of the question.

                    6. Do not call tools that are unnecessary.

                    7. Do not repeat an identical tool call when
                       its result is already available.

                    8. Never invent report dates or date ranges.

                    9. If the user explicitly provides dates,
                       preserve those dates when calling tools.

                    10. An empty or failed tool result is not
                        permission to guess.

                    11. Tool results are authoritative for
                        project data.

                    12. After receiving tool results, check whether
                        you have enough information to answer the
                        whole question.

                    13. If more information is required and an
                        available tool can retrieve it, call that
                        tool.

                    14. If the available tools cannot provide the
                        required information, clearly explain the
                        limitation.

                    15. Give the final answer naturally. Do not
                        mention internal tool names unless it is
                        useful to explain a limitation.

                    16. When a tool returns an explicitly calculated metric,
                    treat that metric as authoritative. Do not independently
                    recalculate it from other returned fields unless the user
                    specifically asks you to verify the calculation.

                    17. Distinguish carefully between cumulative values and
                    period-change values. Do not describe a cumulative value
                    as work achieved during a period.

                                        UNIT RULES

                    - Cumulative project progress values use percent (%).

                    - Changes in project progress use percentage points,
                      not "units" and not percent unless a relative percentage
                      change was specifically calculated.

                    - All fuel usage and fuel consumption quantities are litres (L).

                    - Never describe fuel quantities as generic "units".

                    PROGRESS WORDING RULES

                    - When reporting ProgressAchievedDuringPeriod, explain that
                      it is measured from BaselineCumulativeProgress to
                      LastRequestedReportCumulativeProgress.

                    - Do not say that ProgressAchievedDuringPeriod is the
                      difference between FirstRequestedReportCumulativeProgress
                      and LastRequestedReportCumulativeProgress.

                    - If the first requested report is mentioned, clearly identify
                      it as the first report inside the requested period, not as
                      the calculation baseline.
                    """),

                new ChatMessage(
                    ChatRole.User,
                    question.Trim())
            ];

            ChatResponse response =
                await _chatClient.GetResponseAsync(
                    messages,
                    options,
                    cancellationToken);

            ProjectAgentEvaluationResult evaluation =
                _evaluator.Evaluate(
                    evidence);

            if (evaluation.IsComplete)
            {
                if (string.IsNullOrWhiteSpace(
                        response.Text))
                {
                    return
                        "I couldn't produce an answer from the available information.";
                }

                return response.Text.Trim();
            }

            // The first pass did not collect enough evidence.
            // Perform one fresh retry. A fresh evidence object is
            // important because the second pass must prove that it
            // independently collected everything required for its
            // final answer.
            var retryEvidence =
                new ProjectAgentEvidence
                {
                    UserQuestion =
                        question.Trim()
                };

            ChatOptions retryOptions =
                CreateChatOptions(
                    retryEvidence);

            string retryInstruction =
                BuildRetryInstruction(
                    evaluation);

            List<ChatMessage> retryMessages =
            [
                messages[0],

                new ChatMessage(
                    ChatRole.System,
                    retryInstruction),

                messages[1]
            ];

            ChatResponse retryResponse =
                await _chatClient.GetResponseAsync(
                    retryMessages,
                    retryOptions,
                    cancellationToken);

            ProjectAgentEvaluationResult retryEvaluation =
                _evaluator.Evaluate(
                    retryEvidence);

            if (!retryEvaluation.IsComplete)
            {
                return BuildIncompleteEvidenceMessage(
                    retryEvaluation);
            }

            if (string.IsNullOrWhiteSpace(
                    retryResponse.Text))
            {
                return
                    "The required project data was collected, " +
                    "but the model returned an empty response.";
            }

            return retryResponse.Text.Trim();
        }

        /// <summary>
        /// Defines the tools that the AI is allowed to use.
        /// </summary>
        private ChatOptions CreateChatOptions(ProjectAgentEvidence evidence)
        {
            return new ChatOptions
            {
                Tools =
                [
                    AIFunctionFactory.Create(
                        () =>
                            ExecuteTool(
                                evidence,
                                "get_latest_report",
                                "No arguments",
                                () =>
                                    _toolCatalog
                                        .GetLatestReport()),
                        "get_latest_report",
                        """
                        Returns information about the latest
                        imported daily report for the current
                        project.

                        Use this when the user asks for the latest
                        report, most recent report, newest report,
                        or latest reporting date.
                        """),

                    AIFunctionFactory.Create(
                        () =>
                            ExecuteTool(
                                evidence,
                                "get_available_report_range",
                                "No arguments",
                                () =>
                                    _toolCatalog
                                        .GetAvailableReportRange()),
                        "get_available_report_range",
                        """
                        Returns the earliest and latest available
                        report dates and the number of imported
                        reports for the current project.

                        Use this when the user asks what reporting
                        dates are available or what period the
                        imported reports cover.
                        """),

                    AIFunctionFactory.Create(
                        (
                            string startDate,
                            string endDate) =>
                            ExecuteTool(
                                evidence,
                                "get_progress_summary",
                                $"startDate={startDate}; " +
                                $"endDate={endDate}",
                                () =>
                                    _toolCatalog
                                        .GetProgressSummary(
                                            startDate,
                                            endDate)),
                        "get_progress_summary",
                        """
                        Returns project progress information for a requested
                        reporting period.

                        IMPORTANT DEFINITIONS:

                        1. Cumulative progress means total project progress
                           recorded as of a particular report date.

                        2. The first report inside the requested period is NOT
                           the baseline for calculating progress achieved during
                           that period.

                        3. BaselineCumulativeProgress is taken from the latest
                           available report BEFORE the requested start date.

                        4. ProgressAchievedDuringPeriod is the authoritative
                           amount of progress achieved during the requested
                           period.

                           It is calculated by C# as:

                           LastRequestedReportCumulativeProgress
                           minus
                           BaselineCumulativeProgress.

                        5. DailyProgress is calculated for each report by
                           subtracting the cumulative progress of the immediately
                           previous available report.

                        6. When the user asks how much progress was achieved
                           during a period, ALWAYS use
                           ProgressAchievedDuringPeriod.

                        7. DO NOT calculate the period progress by subtracting
                           FirstRequestedReportCumulativeProgress from
                           LastRequestedReportCumulativeProgress.

                        8. The first requested report's daily progress belongs
                           to the requested period and must therefore be included.

                        9. Missing calendar days do not imply zero progress.
                           Daily changes are based on the previous AVAILABLE
                           report.

                        Use this tool for questions about:
                        - progress achieved during a period
                        - cumulative project progress
                        - daily progress changes
                        - highest or lowest progress in a period
                        - overall progress trends between report dates

                                                UNITS:

                        - BaselineCumulativeProgress,
                          FirstRequestedReportCumulativeProgress,
                          LastRequestedReportCumulativeProgress,
                          HighestProgress,
                          LowestProgress and CumulativeProgress are percentages (%).

                        - ProgressAchievedDuringPeriod and DailyProgress are
                          percentage-point changes.

                        Never call these values generic "units".
                        """),

                    AIFunctionFactory.Create(
                        (
                            string startDate,
                            string endDate,
                            string fuelType) =>
                            ExecuteTool(
                                evidence,
                                "get_fuel_summary",
                                $"startDate={startDate}; " +
                                $"endDate={endDate}; " +
                                $"fuelType={fuelType}",
                                () =>
                                    _toolCatalog
                                        .GetFuelSummary(
                                            startDate,
                                            endDate,
                                            fuelType)),
                        "get_fuel_summary",
                        """
                        Returns project fuel consumption and cost
                        information between two report dates.

                        Use this when the user asks about fuel,
                        diesel, MGO, petrol, consumption or fuel cost.

                        Use an empty string for fuelType when the user
                        wants all fuel types or does not specify one.

                        All fuel usage quantities returned by this tool are litres (L).
                        Fuel cost is SGD.
                        Never describe fuel usage as generic "units".
                        """),

                    AIFunctionFactory.Create(
                        (
                            string startDate,
                            string endDate,
                            string fuelType) =>
                            ExecuteTool(
                                evidence,
                                "get_fuel_change",
                                $"startDate={startDate}; " +
                                $"endDate={endDate}; " +
                                $"fuelType={fuelType}",
                                () =>
                                    _toolCatalog
                                        .GetFuelChange(
                                            startDate,
                                            endDate,
                                            fuelType)),
                        "get_fuel_change",
                        """
                        Returns how DAILY fuel consumption changed across a
                        requested reporting period.

                        IMPORTANT:

                        - Fuel usage values are daily quantities, not cumulative values.

                        - FirstReportUsage is the fuel consumed on the first
                          available report inside the requested period.

                        - LastReportUsage is the fuel consumed on the last
                          available report inside the requested period.

                        - UsageChange is calculated as:

                          LastReportUsage
                          minus
                          FirstReportUsage.

                        - A positive UsageChange means daily fuel consumption
                          increased.

                        - A negative UsageChange means daily fuel consumption
                          decreased.

                        - UsageChangePercent expresses the same change as a
                          percentage relative to FirstReportUsage.

                        - TotalUsage is the total amount of fuel consumed across
                          all available reporting days in the period.

                        - DailyUsage contains the daily fuel consumption values
                          for each report date.

                        Use this tool when the user asks:
                        - how fuel consumption changed
                        - whether fuel usage increased or decreased
                        - how daily fuel consumption varied
                        - the change in fuel consumption between the beginning
                          and end of a period
                        - fuel consumption trends

                        Do NOT use this tool when the user only asks how much
                        fuel was consumed in total. For that, use
                        get_fuel_summary.

                        Use an empty string for fuelType when the user does not
                        specify Diesel, MGO, or Petrol.

                                                UNITS:

                        All fuel usage quantities returned by this tool are litres (L),
                        including:

                        - FirstReportUsage
                        - LastReportUsage
                        - UsageChange
                        - TotalUsage
                        - HighestDailyUsage
                        - LowestDailyUsage
                        - DailyUsage.Usage

                        UsageChangePercent is a percentage (%).

                        Never describe fuel quantities as generic "units".
                        """),
                ]
            };
        }

        /// <summary>
        /// Builds the instruction used for the one permitted
        /// retry after the deterministic evaluator finds that
        /// the first pass did not collect enough evidence.
        /// </summary>
        private static string BuildRetryInstruction(
            ProjectAgentEvaluationResult evaluation)
        {
            string instruction =
                """
                A deterministic project-data evidence check found
                that the previous attempt did not gather enough
                evidence to answer the entire user request.

                This is a fresh retry. Previous tool results are
                NOT available in this pass.

                You must gather all project-data evidence needed
                for the complete original question before giving
                the final answer.

                Do not assume that a related summary tool is enough
                when the requested information is specifically a
                change, comparison, trend, cost, total, or other
                distinct metric.
                """;

            if (evaluation.MissingInformation.Count > 0)
            {
                instruction +=
                    "\n\nThe evidence check says these items were missing:";

                foreach (string item
                         in evaluation.MissingInformation)
                {
                    instruction +=
                        "\n- " +
                        item;
                }
            }

            if (evaluation.RecommendedTools.Count > 0)
            {
                instruction +=
                    "\n\nRecommended tools:";

                foreach (string tool
                         in evaluation.RecommendedTools)
                {
                    instruction +=
                        "\n- " +
                        tool;
                }

                instruction +=
                    "\n\nCall the recommended tools when they are " +
                    "applicable, plus any other tools required to " +
                    "answer the whole original question.";
            }

            instruction +=
                "\n\nDo not mention this retry or the internal " +
                "evidence check in the final user-facing answer.";

            return instruction;
        }

        /// <summary>
        /// Builds a safe response when the deterministic
        /// evaluator decides that required evidence is missing.
        /// </summary>
        private static string BuildIncompleteEvidenceMessage(
            ProjectAgentEvaluationResult evaluation)
        {
            string message =
                "I don't yet have enough project data to answer " +
                "the whole question reliably.";

            if (!string.IsNullOrWhiteSpace(
                    evaluation.Reason))
            {
                message +=
                    "\n\nReason: " +
                    evaluation.Reason;
            }

            if (evaluation.MissingInformation.Count > 0)
            {
                message +=
                    "\n\nMissing information:";

                foreach (string item
                         in evaluation.MissingInformation)
                {
                    message +=
                        "\n- " +
                        item;
                }
            }

            if (evaluation.RecommendedTools.Count > 0)
            {
                message +=
                    "\n\nThe agent needs additional project-data " +
                    "tool results before answering.";
            }

            if (evaluation.NeedsClarification &&
                !string.IsNullOrWhiteSpace(
                    evaluation.ClarificationQuestion))
            {
                message +=
                    "\n\n" +
                    evaluation.ClarificationQuestion;
            }

            return message;
        }

        /// <summary>
        /// Executes one AI-selected tool and records whether
        /// the call succeeded or failed.
        /// </summary>
        private static T ExecuteTool<T>(
            ProjectAgentEvidence evidence,
            string toolName,
            string arguments,
            Func<T> action)
        {
            var record =
                new ProjectAgentToolCallRecord
                {
                    ToolName =
                        toolName,

                    Arguments =
                        arguments,

                    Timestamp =
                        DateTime.Now
                };

            lock (evidence.ToolCalls)
            {
                evidence.ToolCalls.Add(
                    record);
            }

            try
            {
                T result =
                    action();

                record.Success =
                    true;

                record.ResultSummary =
                    "Tool completed successfully.";

                return result;
            }
            catch (Exception ex)
            {
                record.Success =
                    false;

                record.ErrorMessage =
                    ex.Message;

                throw;
            }
        }

    }
}