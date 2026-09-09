using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Project_Manager.Desktop.Models;

namespace Project_Manager.Desktop.Services
{
    /// <summary>
    /// Performs deterministic checks to determine whether
    /// the tools executed during an agent request provide
    /// enough evidence to answer the user's question.
    ///
    /// This evaluator does NOT ask the LLM whether its own
    /// answer is good enough.
    /// </summary>
    public sealed class ProjectAgentEvaluator
    {
        public ProjectAgentEvaluationResult Evaluate(
            ProjectAgentEvidence evidence)
        {
            if (evidence is null)
            {
                throw new ArgumentNullException(
                    nameof(evidence));
            }

            string question =
                evidence.UserQuestion
                    .Trim()
                    .ToLowerInvariant();

            var missingInformation =
                new List<string>();

            var recommendedTools =
                new List<string>();

            bool asksAboutProgress =
                ContainsAny(
                    question,
                    "progress",
                    "completion",
                    "completed");

            bool asksAboutFuel =
                ContainsAny(
                    question,
                    "fuel",
                    "diesel",
                    "mgo",
                    "petrol",
                    "gasoline");

            bool asksAboutChange =
                ContainsAny(
                    question,
                    "change",
                    "changed",
                    "increase",
                    "increased",
                    "decrease",
                    "decreased",
                    "trend",
                    "trended",
                    "vary",
                    "varied",
                    "difference",
                    "compare",
                    "compared");

            bool explicitlyRequestsWebSearch =
                ContainsAny(
                    question,
                    "search online",
                    "search the web",
                    "search internet",
                    "look online",
                    "look it up",
                    "verify online",
                    "find online",
                    "find sources");

            bool explicitlyRequestsWebSearch =
    ContainsAny(
        question,
        "search online",
        "search the web",
        "search internet",
        "look online",
        "look it up",
        "verify online",
        "find online",
        "find sources");

            bool containsCurrentLanguage =
                ContainsAny(
                    question,
                    "latest",
                    "current",
                    "currently",
                    "today",
                    "recent",
                    "recently",
                    "news",
                    "this week",
                    "this month");

            bool asksAboutExternalInformation =
                ContainsAny(
                    question,
                    "news",
                    "weather",
                    "market",
                    "price",
                    "regulation",
                    "regulations",
                    "law",
                    "laws",
                    "policy",
                    "policies",
                    "government",
                    "mom",
                    "bca",
                    "industry",
                    "economy",
                    "company news");

            bool asksAboutInternalProjectData =
                ContainsAny(
                    question,
                    "report",
                    "reports",
                    "progress",
                    "fuel",
                    "personnel",
                    "equipment",
                    "project status",
                    "daily report",
                    "imported report");

            bool requiresWebSearch =
                explicitlyRequestsWebSearch ||
                (
                    containsCurrentLanguage &&
                    asksAboutExternalInformation
                );

            bool dependsOnCurrentDateTime =
                ContainsAny(
                    question,
                    "today",
                    "now",
                    "yesterday",
                    "this week",
                    "last week",
                    "this month",
                    "last month",
                    "how long ago");

            /*
             * PROGRESS
             *
             * At the moment get_progress_summary provides:
             * - cumulative progress
             * - progress achieved during the period
             * - daily progress changes
             *
             * Therefore it is sufficient for both normal
             * progress questions and progress-change questions.
             */
            if (asksAboutProgress)
            {
                if (!evidence.HasSuccessfulTool(
                        "get_progress_summary"))
                {
                    missingInformation.Add(
                        asksAboutChange
                            ? "Project progress change data"
                            : "Project progress data");

                    AddToolOnce(
                        recommendedTools,
                        "get_progress_summary");
                }
            }

            /*
             * FUEL
             *
             * There are intentionally two different tools:
             *
             * get_fuel_summary
             *     -> total consumption and cost
             *
             * get_fuel_change
             *     -> daily consumption change and trend
             */
            if (asksAboutFuel)
            {
                if (asksAboutChange)
                {
                    if (!evidence.HasSuccessfulTool(
                            "get_fuel_change"))
                    {
                        missingInformation.Add(
                            "Fuel consumption change data");

                        AddToolOnce(
                            recommendedTools,
                            "get_fuel_change");
                    }
                }
                else
                {
                    if (!evidence.HasSuccessfulTool(
                            "get_fuel_summary"))
                    {
                        missingInformation.Add(
                            "Fuel consumption summary data");

                        AddToolOnce(
                            recommendedTools,
                            "get_fuel_summary");
                    }
                }
            }

            /*
             * A failed tool call should never silently count
             * as sufficient evidence.
             */
            if (evidence.FailedToolCount > 0 &&
                evidence.SuccessfulToolCount == 0)
            {
                return new ProjectAgentEvaluationResult
                {
                    IsComplete = false,

                    Reason =
                        "The required project-data tools did not " +
                        "complete successfully.",

                    MissingInformation =
                        missingInformation,

                    RecommendedTools =
                        recommendedTools
                };
            }

            /*
 * CURRENT DATE / TIME
 */
            if (dependsOnCurrentDateTime)
            {
                if (!evidence.HasSuccessfulTool(
                        "get_current_datetime"))
                {
                    missingInformation.Add(
                        "Current date or time context");

                    AddToolOnce(
                        recommendedTools,
                        "get_current_datetime");
                }
            }

            /*
             * WEB SEARCH
             *
             * Current/external information should not be answered
             * from the model's training knowledge alone.
             */
            if (explicitlyRequestsWebSearch ||
                asksForCurrentExternalInformation)
            {
                if (!evidence.HasSuccessfulTool(
                        "search_web"))
                {
                    missingInformation.Add(
                        "Current external information from the Internet");

                    AddToolOnce(
                        recommendedTools,
                        "search_web");
                }
            }

            if (missingInformation.Count > 0)
            {
                return new ProjectAgentEvaluationResult
                {
                    IsComplete = false,

                    Reason =
                        "The collected evidence does not cover " +
                        "every part of the user's request.",

                    MissingInformation =
                        missingInformation,

                    RecommendedTools =
                        recommendedTools
                };
            }

            return new ProjectAgentEvaluationResult
            {
                IsComplete = true,

                Reason =
                    "All currently recognized progress and fuel " +
                    "requirements are supported by successful " +
                    "tool results."
            };
        }

        private static bool ContainsAny(
            string text,
            params string[] terms)
        {
            foreach (string term in terms)
            {
                if (text.Contains(
                        term,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static void AddToolOnce(
            List<string> tools,
            string toolName)
        {
            if (!tools.Contains(
                    toolName,
                    StringComparer.OrdinalIgnoreCase))
            {
                tools.Add(
                    toolName);
            }
        }
    }
}