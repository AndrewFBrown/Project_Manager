using Project_Manager.Desktop.Models;
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Services
{
    public sealed class ProjectQuestionRouterService
    {
        private readonly HttpClient _httpClient;
        private readonly string _modelName;

        private static readonly JsonSerializerOptions JsonOptions =
            new()
            {
                PropertyNameCaseInsensitive = true
            };

        public ProjectQuestionRouterService(
            string endpoint,
            string modelName)
        {
            _modelName = modelName;

            _httpClient =
                new HttpClient
                {
                    BaseAddress =
                        new Uri(
                            endpoint.EndsWith("/")
                                ? endpoint
                                : endpoint + "/"),

                    Timeout =
                        TimeSpan.FromMinutes(2)
                };
        }

        public async Task<ProjectQuestionRoute> RouteAsync(
            string question,
            ProjectConversationContext conversationContext,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                throw new ArgumentException(
                    "The question cannot be empty.",
                    nameof(question));
            }

            if (!conversationContext.HasPendingClarification)
            {
                ProjectQuestionRoute? fastRoute =
                    TryCreateFastRoute(
                        question);

                if (fastRoute is not null)
                {
                    fastRoute.TurnType =
                        "new_request";

                    fastRoute.ResolvedQuestion =
                        question.Trim();

                    return fastRoute;
                }
            }

            string currentDate =
                DateTime.Today
                    .ToString("yyyy-MM-dd");

            string previousAnswer =
                conversationContext.LastAssistantAnswer
                ?? string.Empty;

            if (previousAnswer.Length > 4000)
            {
                previousAnswer =
                    previousAnswer[..4000];
            }

            var contextForPrompt =
                new
                {
                    conversationContext.LastUserQuestion,
                    conversationContext.LastResolvedQuestion,

                    LastAssistantAnswer =
                        previousAnswer,

                    conversationContext.LastDomain,
                    conversationContext.LastOperation,

                    conversationContext.StartDate,
                    conversationContext.EndDate,
                    conversationContext.TargetDate,
                    conversationContext.SecondStartDate,
                    conversationContext.SecondEndDate,

                    conversationContext.EquipmentName,
                    conversationContext.FuelType,
                    conversationContext.Activity,

                    conversationContext.HasPendingClarification,
                    conversationContext.PendingClarificationQuestion
                };

            string conversationJson =
                JsonSerializer.Serialize(
                    contextForPrompt,
                    JsonOptions);

            var request =
                new
                {
                    model =
                        _modelName,

                    stream =
                        false,

                    messages =
                        new object[]
                        {
                            new
                            {
                                role = "system",

                                content =
                                    BuildSystemPrompt(
                                        currentDate)
                            },

                            new
                            {
                                role = "system",

                                content =
                                    "PREVIOUS CONVERSATION STATE:\n" +
                                    conversationJson
                            },

                            new
                            {
                                role = "user",
                                content = question.Trim()
                            }
                        },

                    format =
                        CreateRouteSchema(),

                    options =
                        new
                        {
                            temperature = 0
                        },

                    keep_alive =
                        -1
                };

            using HttpResponseMessage response =
                await _httpClient.PostAsJsonAsync(
                    "api/chat",
                    request,
                    JsonOptions,
                    cancellationToken);

            string rawResponse =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    "Ollama conversation planning failed.\n\n" +
                    rawResponse);
            }

            OllamaChatResponse? wrapper =
                JsonSerializer.Deserialize<OllamaChatResponse>(
                    rawResponse,
                    JsonOptions);

            string routeJson =
                wrapper?.Message?.Content
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(routeJson))
            {
                throw new InvalidOperationException(
                    "The local model returned an empty " +
                    "conversation plan.");
            }

            ProjectQuestionRoute? route =
                JsonSerializer.Deserialize<ProjectQuestionRoute>(
                    routeJson,
                    JsonOptions);

            if (route is null)
            {
                throw new InvalidOperationException(
                    "The conversation plan could not be parsed.");
            }

            NormalizeRoute(
                route);

            if (string.IsNullOrWhiteSpace(
                    route.ResolvedQuestion))
            {
                route.ResolvedQuestion =
                    question.Trim();
            }

            string validationText =
                route.ResolvedQuestion;

            // First decide whether this is simply a knowledge/chat
            // question rather than a request to query project data.
            ApplyGeneralKnowledgeOverride(
                route,
                validationText);

            ApplyRelativePeriodOverrides(
                route,
                validationText);

            ApplyOperationOverrides(
                route,
                validationText);

            ApplyDeterministicValidation(
                route,
                validationText);

            return route;
        }

        private static ProjectQuestionRoute?
            TryCreateFastRoute(
                string question)
        {
            string text =
                question
                    .Trim()
                    .ToLowerInvariant();

            bool mentionsReport =
                text.Contains("report");

            if (mentionsReport &&
                ContainsAny(
                    text,
                    "latest report",
                    "newest report",
                    "most recent report",
                    "last report",
                    "latest daily report",
                    "newest daily report"))
            {
                return new ProjectQuestionRoute
                {
                    Domain = "project",
                    Operation = "latest",
                    NeedsClarification = false
                };
            }

            if (mentionsReport &&
                ContainsAny(
                    text,
                    "how many",
                    "available",
                    "what dates",
                    "which dates",
                    "date range",
                    "how far back",
                    "earliest",
                    "oldest",
                    "first report",
                    "report coverage"))
            {
                return new ProjectQuestionRoute
                {
                    Domain = "project",
                    Operation = "range",
                    NeedsClarification = false
                };
            }

            if (ContainsAny(
                    text,
                    "project status",
                    "current status",
                    "current project status",
                    "how is the project",
                    "overall project status"))
            {
                return new ProjectQuestionRoute
                {
                    Domain = "project",
                    Operation = "status",
                    NeedsClarification = false
                };
            }

            return null;
        }

        private static bool ContainsAny(
            string text,
            params string[] phrases)
        {
            foreach (string phrase in phrases)
            {
                if (text.Contains(phrase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string BuildSystemPrompt(
            string currentDate)
        {
            return $$"""
                You are the conversation planner for a
                construction project reporting assistant.

                Current date: {{currentDate}}.

                You DO NOT answer the user's question.
                Interpret the current user message together with
                PREVIOUS CONVERSATION STATE and return one complete
                JSON plan matching the supplied schema.

                TURN TYPE:
                new_request
                follow_up
                clarification_answer
                general_chat

                DOMAIN:
                general
                project
                progress
                fuel
                personnel
                financial
                activities
                data_quality
                unknown

                OPERATION:
                chat
                latest
                status
                range
                summary
                trend
                explain_change
                compare
                list
                unknown

                IMPORTANT BOUNDARY BETWEEN CHAT AND PROJECT DATA:

                Domain does NOT mean the subject mentioned in the
                sentence. Domain means which PROJECT DATABASE tool
                is needed.

                If the user is only asking for general knowledge,
                definitions, terminology, or conceptual differences,
                use:
                domain=general
                operation=chat

                Examples:

                "What is MGO?"
                domain=general
                operation=chat

                "What is the difference between MGO and diesel?"
                domain=general
                operation=chat

                "What is a dredger?"
                domain=general
                operation=chat

                "Why do marine vessels use MGO?"
                domain=general
                operation=chat

                The operation "compare" is ONLY for comparing project
                data, such as two reporting periods. It is NOT for
                comparing the meanings or properties of two concepts.

                Example:
                "Compare diesel usage in May and June 2026"
                domain=fuel
                operation=compare

                resolvedQuestion must be a complete standalone
                sentence representing what the user currently means.

                Resolve references such as:
                it, that, those, same period, what about,
                only diesel, only MGO, why, which one,
                what changed, the week before.

                Previous:
                "How much fuel did we use from 1 June 2026 to
                16 June 2026?"
                Current:
                "Only diesel?"

                Result:
                turnType=follow_up
                resolvedQuestion="How much diesel was used from
                2026-06-01 to 2026-06-16?"
                domain=fuel
                operation=summary
                startDate=2026-06-01
                endDate=2026-06-16
                fuelType=DIESEL

                Previous:
                "How much diesel did we use from 1 June 2026 to
                16 June 2026?"
                Current:
                "What about MGO?"

                Result:
                turnType=follow_up
                domain=fuel
                operation=summary
                startDate=2026-06-01
                endDate=2026-06-16
                fuelType=MGO

                Previous:
                "How much diesel did we use from 1 June 2026 to
                16 June 2026?"
                Current:
                "What about personnel?"

                Result:
                turnType=follow_up
                resolvedQuestion="Summarize personnel from
                2026-06-01 to 2026-06-16."
                domain=personnel
                operation=summary
                startDate=2026-06-01
                endDate=2026-06-16
                fuelType=""

                Previous:
                "Summarize progress from 1 June 2026 to
                16 June 2026."
                Current:
                "Why did it drop?"

                Result:
                turnType=follow_up
                resolvedQuestion="Explain the progress drop from
                2026-06-01 to 2026-06-16."
                domain=progress
                operation=explain_change
                startDate=2026-06-01
                endDate=2026-06-16

                If a previous assistant answer identifies a specific
                progress-drop date and the user asks "What changed
                specifically?", use that date as targetDate.

                CLARIFICATION EXAMPLE

                Previous request:
                "How much fuel did we use?"
                Previous assistant:
                "Which reporting period should I use?"
                HasPendingClarification=true
                Current:
                "June 2026"

                Result:
                turnType=clarification_answer
                resolvedQuestion="How much fuel was used from
                2026-06-01 to 2026-06-30?"
                domain=fuel
                operation=summary
                startDate=2026-06-01
                endDate=2026-06-30
                fuelType=""
                needsClarification=false

                RULES:
                1. Use yyyy-MM-dd for dates.
                2. Empty string means not specified.
                3. Never invent project facts.
                4. Reuse previous dates only when the current message
                   clearly continues the same reporting period.
                5. Do not blindly reuse domain-specific filters.
                6. Fuel filters belong only to fuel questions.
                7. Fuel type must be "", DIESEL, MGO, or PETROL.
                8. latest, status, and range normally need no dates.
                9. summary and trend normally need a date range.
                10. explain_change may use targetDate or a date range.
                11. compare requires two date ranges.
                12. If required information cannot be determined from
                    the current message and previous state, set
                    needsClarification=true.
                13. Do not ask for information already available in
                    previous conversation state.
                14. Only create the route. Do not execute tools.
                """;
        }

        private static object CreateRouteSchema()
        {
            return new
            {
                type = "object",

                properties =
                    new
                    {
                        turnType =
                            new
                            {
                                type = "string",
                                @enum =
                                    new[]
                                    {
                                        "new_request",
                                        "follow_up",
                                        "clarification_answer",
                                        "general_chat"
                                    }
                            },

                        resolvedQuestion =
                            new { type = "string" },

                        domain =
                            new
                            {
                                type = "string",
                                @enum =
                                    new[]
                                    {
                                        "general",
                                        "project",
                                        "progress",
                                        "fuel",
                                        "personnel",
                                        "financial",
                                        "activities",
                                        "data_quality",
                                        "unknown"
                                    }
                            },

                        operation =
                            new
                            {
                                type = "string",
                                @enum =
                                    new[]
                                    {
                                        "chat",
                                        "latest",
                                        "status",
                                        "range",
                                        "summary",
                                        "trend",
                                        "explain_change",
                                        "compare",
                                        "list",
                                        "unknown"
                                    }
                            },

                        startDate =
                            new { type = "string" },

                        endDate =
                            new { type = "string" },

                        targetDate =
                            new { type = "string" },

                        secondStartDate =
                            new { type = "string" },

                        secondEndDate =
                            new { type = "string" },

                        equipmentName =
                            new { type = "string" },

                        fuelType =
                            new
                            {
                                type = "string",
                                @enum =
                                    new[]
                                    {
                                        "",
                                        "DIESEL",
                                        "MGO",
                                        "PETROL"
                                    }
                            },

                        activity =
                            new { type = "string" },

                        needsClarification =
                            new { type = "boolean" },

                        clarificationQuestion =
                            new { type = "string" }
                    },

                required =
                    new[]
                    {
                        "turnType",
                        "resolvedQuestion",
                        "domain",
                        "operation",
                        "startDate",
                        "endDate",
                        "targetDate",
                        "secondStartDate",
                        "secondEndDate",
                        "equipmentName",
                        "fuelType",
                        "activity",
                        "needsClarification",
                        "clarificationQuestion"
                    },

                additionalProperties =
                    false
            };
        }

        private static void NormalizeRoute(
            ProjectQuestionRoute route)
        {
            route.TurnType =
                NormalizeToken(
                    route.TurnType);

            route.ResolvedQuestion =
                (route.ResolvedQuestion ?? string.Empty)
                    .Trim();

            route.Domain =
                NormalizeToken(
                    route.Domain);

            route.Operation =
                NormalizeToken(
                    route.Operation);

            route.StartDate =
                NormalizeDate(
                    route.StartDate);

            route.EndDate =
                NormalizeDate(
                    route.EndDate);

            route.TargetDate =
                NormalizeDate(
                    route.TargetDate);

            route.SecondStartDate =
                NormalizeDate(
                    route.SecondStartDate);

            route.SecondEndDate =
                NormalizeDate(
                    route.SecondEndDate);

            route.EquipmentName =
                (route.EquipmentName ?? string.Empty)
                    .Trim();

            route.Activity =
                (route.Activity ?? string.Empty)
                    .Trim();

            route.FuelType =
                (route.FuelType ?? string.Empty)
                    .Trim()
                    .ToUpperInvariant();

            route.ClarificationQuestion =
                (route.ClarificationQuestion ?? string.Empty)
                    .Trim();
        }

        private static void ApplyGeneralKnowledgeOverride(
            ProjectQuestionRoute route,
            string question)
        {
            string text =
                (question ?? string.Empty)
                    .Trim()
                    .ToLowerInvariant();

            bool looksConceptual =
                ContainsAny(
                    text,
                    "what is ",
                    "what's ",
                    "what are ",
                    "what does ",
                    "define ",
                    "meaning of",
                    "difference between",
                    "differences between",
                    "how is ",
                    "how are ",
                    "explain what ",
                    "tell me what ");

            // These phrases usually indicate that the user wants
            // actual project records/calculations rather than a
            // general explanation.
            bool asksForProjectData =
                ContainsAny(
                    text,
                    "how much",
                    "how many",
                    "usage",
                    "used",
                    "consumption",
                    "total",
                    "cost",
                    "price",
                    "revenue",
                    "budget",
                    "margin",
                    "progress",
                    "personnel",
                    "report",
                    "latest",
                    "available",
                    "trend",
                    "summarize",
                    "summary",
                    "show me",
                    "list ");

            bool hasRouteDates =
                !string.IsNullOrWhiteSpace(
                    route.StartDate) ||
                !string.IsNullOrWhiteSpace(
                    route.EndDate) ||
                !string.IsNullOrWhiteSpace(
                    route.TargetDate) ||
                !string.IsNullOrWhiteSpace(
                    route.SecondStartDate) ||
                !string.IsNullOrWhiteSpace(
                    route.SecondEndDate);

            if (!looksConceptual ||
                asksForProjectData ||
                hasRouteDates)
            {
                return;
            }

            route.TurnType =
                "general_chat";

            route.Domain =
                "general";

            route.Operation =
                "chat";

            route.StartDate =
                string.Empty;

            route.EndDate =
                string.Empty;

            route.TargetDate =
                string.Empty;

            route.SecondStartDate =
                string.Empty;

            route.SecondEndDate =
                string.Empty;

            route.EquipmentName =
                string.Empty;

            route.FuelType =
                string.Empty;

            route.Activity =
                string.Empty;

            ClearClarification(
                route);
        }

        private static void ApplyDeterministicValidation(
            ProjectQuestionRoute route,
            string originalQuestion)
        {
            // ----------------------------------------------------
            // Remove parameters that do not apply to the selected
            // operation. Never allow the model to invent filters.
            // ----------------------------------------------------

            if (route.Operation != "explain_change")
            {
                route.TargetDate =
                    string.Empty;
            }

            if (route.Operation != "compare")
            {
                route.SecondStartDate =
                    string.Empty;

                route.SecondEndDate =
                    string.Empty;
            }

            // Equipment is optional, but only accept it if the
            // user actually mentioned that equipment name.
            if (!string.IsNullOrWhiteSpace(
                    route.EquipmentName) &&
                !originalQuestion.Contains(
                    route.EquipmentName,
                    StringComparison.OrdinalIgnoreCase))
            {
                route.EquipmentName =
                    string.Empty;
            }

            // Same protection for activity names.
            if (!string.IsNullOrWhiteSpace(
                    route.Activity) &&
                !originalQuestion.Contains(
                    route.Activity,
                    StringComparison.OrdinalIgnoreCase))
            {
                route.Activity =
                    string.Empty;
            }

            // Fuel type is already determined explicitly by
            // GetExplicitFuelType(), so the LLM cannot invent it.
            route.FuelType =
                GetExplicitFuelType(
                    originalQuestion);

            if (route.Domain == "general" &&
                route.Operation == "chat")
            {
                ClearClarification(route);
                return;
            }

            if (route.Domain == "project" &&
                route.Operation is
                    "latest"
                    or "status"
                    or "range")
            {
                ClearClarification(route);
                return;
            }

            if (route.Operation == "explain_change")
            {
                bool hasTargetDate =
                    !string.IsNullOrWhiteSpace(
                        route.TargetDate);

                bool hasPeriod =
                    HasDateRange(
                        route.StartDate,
                        route.EndDate);

                if (!hasTargetDate &&
                    !hasPeriod)
                {
                    RequireClarification(
                        route,
                        "Which report date or reporting period should I investigate?");
                }
                else
                {
                    ClearClarification(route);
                }

                return;
            }

            if (route.Operation == "compare")
            {
                bool firstRange =
                    HasDateRange(
                        route.StartDate,
                        route.EndDate);

                bool secondRange =
                    HasDateRange(
                        route.SecondStartDate,
                        route.SecondEndDate);

                if (!firstRange ||
                    !secondRange)
                {
                    RequireClarification(
                        route,
                        "Which two reporting periods would you like me to compare?");
                }
                else
                {
                    ClearClarification(route);
                }

                return;
            }

            if (route.Operation is
                "summary"
                or "trend")
            {
                if (!HasDateRange(
                        route.StartDate,
                        route.EndDate))
                {
                    RequireClarification(
                        route,
                        BuildDateQuestion(
                            route.Domain,
                            route.Operation));
                }
                else
                {
                    ClearClarification(route);
                }

                return;
            }

            if (route.Domain == "unknown" ||
                route.Operation == "unknown")
            {
                RequireClarification(
                    route,
                    "Could you rephrase what project information you want?");
            }
        }

        private static string BuildDateQuestion(
            string domain,
            string operation)
        {
            if (domain == "fuel")
            {
                return operation == "trend"
                    ? "Which reporting period should I use for the fuel trend?"
                    : "Which reporting period should I use for the fuel summary?";
            }

            if (domain == "progress")
            {
                return operation == "trend"
                    ? "Which reporting period should I use for the progress trend?"
                    : "Which reporting period should I use for the progress summary?";
            }

            if (domain == "personnel")
            {
                return "Which reporting period should I use for the personnel data?";
            }

            if (domain == "financial")
            {
                return "Which reporting period should I use for the financial data?";
            }

            if (domain == "activities")
            {
                return "Which reporting period should I use for the activity data?";
            }

            if (domain == "data_quality")
            {
                return "Which reporting period should I check for data-quality issues?";
            }

            return "Which reporting period should I use?";
        }

        private static bool HasDateRange(
            string startDate,
            string endDate)
        {
            return
                !string.IsNullOrWhiteSpace(startDate) &&
                !string.IsNullOrWhiteSpace(endDate);
        }

        private static void RequireClarification(
            ProjectQuestionRoute route,
            string question)
        {
            route.NeedsClarification = true;
            route.ClarificationQuestion = question;
        }

        private static void ClearClarification(
            ProjectQuestionRoute route)
        {
            route.NeedsClarification = false;
            route.ClarificationQuestion = string.Empty;
        }

        private static string GetExplicitFuelType(
            string question)
        {
            if (question.Contains(
                    "diesel",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "DIESEL";
            }

            if (question.Contains(
                    "mgo",
                    StringComparison.OrdinalIgnoreCase) ||
                question.Contains(
                    "marine gas oil",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "MGO";
            }

            if (question.Contains(
                    "petrol",
                    StringComparison.OrdinalIgnoreCase) ||
                question.Contains(
                    "gasoline",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "PETROL";
            }

            return string.Empty;
        }

        private static string NormalizeToken(
            string? value)
        {
            return (value ?? string.Empty)
                .Trim()
                .ToLowerInvariant();
        }

        private static string NormalizeDate(
            string? value)
        {
            string text =
                (value ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            return DateTime.TryParse(
                    text,
                    out DateTime date)
                ? date.ToString("yyyy-MM-dd")
                : string.Empty;
        }

        private sealed class OllamaChatResponse
        {
            [JsonPropertyName("message")]
            public OllamaMessage? Message { get; set; }
        }

        private sealed class OllamaMessage
        {
            [JsonPropertyName("content")]
            public string Content { get; set; } =
                string.Empty;
        }

        private static void ApplyRelativePeriodOverrides(
    ProjectQuestionRoute route,
    string originalQuestion)
        {
            string text =
                originalQuestion
                    .Trim()
                    .ToLowerInvariant();

            DateTime today =
                DateTime.Today;

            // Previous complete calendar year.
            if (text.Contains("last whole year") ||
                text.Contains("last calendar year") ||
                text.Contains("previous calendar year"))
            {
                int year =
                    today.Year - 1;

                route.StartDate =
                    new DateTime(
                        year,
                        1,
                        1)
                    .ToString("yyyy-MM-dd");

                route.EndDate =
                    new DateTime(
                        year,
                        12,
                        31)
                    .ToString("yyyy-MM-dd");
            }

            // "Last year" normally means previous calendar year
            // unless the user explicitly says "last 12 months".
            else if (text.Contains("last year") &&
                     !text.Contains("last 12 months"))
            {
                int year =
                    today.Year - 1;

                route.StartDate =
                    new DateTime(
                        year,
                        1,
                        1)
                    .ToString("yyyy-MM-dd");

                route.EndDate =
                    new DateTime(
                        year,
                        12,
                        31)
                    .ToString("yyyy-MM-dd");
            }

            // Rolling twelve-month period.
            else if (text.Contains("last 12 months") ||
                     text.Contains("past 12 months") ||
                     text.Contains("past year"))
            {
                route.StartDate =
                    today
                        .AddYears(-1)
                        .ToString("yyyy-MM-dd");

                route.EndDate =
                    today
                        .ToString("yyyy-MM-dd");
            }

            // Current calendar year to date.
            else if (text.Contains("this year"))
            {
                route.StartDate =
                    new DateTime(
                        today.Year,
                        1,
                        1)
                    .ToString("yyyy-MM-dd");

                route.EndDate =
                    today
                        .ToString("yyyy-MM-dd");
            }
        }

        private static void ApplyOperationOverrides(
    ProjectQuestionRoute route,
    string originalQuestion)
        {
            string text =
                originalQuestion
                    .Trim()
                    .ToLowerInvariant();

            if (route.Domain != "progress")
            {
                return;
            }

            // Explicit trend language.
            if (text.Contains("trend") ||
                text.Contains("over time") ||
                text.Contains("how did progress change") ||
                text.Contains("progress history"))
            {
                route.Operation =
                    "trend";

                return;
            }

            // Generic question asking what progress was
            // during a reporting period.
            if (text.Contains("what was the progress") ||
                text.Contains("summarize the progress") ||
                text.Contains("progress summary"))
            {
                route.Operation =
                    "summary";
            }
        }
    }
}