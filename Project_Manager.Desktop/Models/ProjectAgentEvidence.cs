using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    /// <summary>
    /// Stores the project-data evidence collected
    /// while answering one user question.
    ///
    /// A new instance should be created for every
    /// agent request.
    /// </summary>
    public sealed class ProjectAgentEvidence
    {
        public string UserQuestion { get; set; } =
            string.Empty;

        /// <summary>
        /// Every tool call attempted during this request.
        /// </summary>
        public List<ProjectAgentToolCallRecord> ToolCalls
        {
            get;
            set;
        } = new();

        /// <summary>
        /// Returns true when a tool completed successfully
        /// at least once during this request.
        /// </summary>
        public bool HasSuccessfulTool(
            string toolName)
        {
            return ToolCalls.Exists(
                item =>
                    item.Success &&
                    string.Equals(
                        item.ToolName,
                        toolName,
                        StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Returns the number of successful tool calls.
        /// </summary>
        public int SuccessfulToolCount =>
            ToolCalls.FindAll(
                item => item.Success)
            .Count;

        /// <summary>
        /// Returns the number of failed tool calls.
        /// </summary>
        public int FailedToolCount =>
            ToolCalls.FindAll(
                item => !item.Success)
            .Count;
    }

    /// <summary>
    /// Records one tool invocation made by the agent.
    /// </summary>
    public sealed class ProjectAgentToolCallRecord
    {
        public string ToolName { get; set; } =
            string.Empty;

        /// <summary>
        /// Human-readable description of the arguments.
        /// This is primarily useful for debugging and
        /// evidence evaluation.
        /// </summary>
        public string Arguments { get; set; } =
            string.Empty;

        public bool Success { get; set; }

        /// <summary>
        /// Optional short description of the returned data.
        ///
        /// Do not put the complete database result here.
        /// This is only an evidence summary.
        /// </summary>
        public string ResultSummary { get; set; } =
            string.Empty;

        public string ErrorMessage { get; set; } =
            string.Empty;

        public DateTime Timestamp { get; set; } =
            DateTime.Now;
    }
}
