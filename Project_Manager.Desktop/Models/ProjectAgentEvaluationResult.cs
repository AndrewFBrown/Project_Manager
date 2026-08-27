using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    /// <summary>
    /// Represents the agent's assessment of whether
    /// enough project-data evidence has been collected
    /// to answer the user's question reliably.
    /// </summary>
    public sealed class ProjectAgentEvaluationResult
    {
        /// <summary>
        /// True when the available evidence is sufficient
        /// to answer the entire user request.
        /// </summary>
        public bool IsComplete { get; set; }

        /// <summary>
        /// Explanation of why the evidence is or is not
        /// considered sufficient.
        /// </summary>
        public string Reason { get; set; } =
            string.Empty;

        /// <summary>
        /// Information that is still required before
        /// a reliable answer can be produced.
        /// </summary>
        public List<string> MissingInformation
        {
            get;
            set;
        } = new();

        /// <summary>
        /// Tools that may be useful for obtaining the
        /// missing information.
        /// </summary>
        public List<string> RecommendedTools
        {
            get;
            set;
        } = new();

        /// <summary>
        /// True when the missing information cannot be
        /// determined safely and the user should be asked
        /// for clarification.
        /// </summary>
        public bool NeedsClarification { get; set; }

        /// <summary>
        /// Question to ask the user when clarification
        /// is required.
        /// </summary>
        public string ClarificationQuestion
        {
            get;
            set;
        } = string.Empty;
    }
}