using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Project_Manager.Desktop.Models
{
    /// <summary>
    /// Represents evidence retrieved from an Internet search.
    /// </summary>
    public sealed class WebSearchResult
    {
        public string Query { get; set; } =
            string.Empty;

        public bool Success { get; set; }

        public string ErrorMessage { get; set; } =
            string.Empty;

        public DateTime SearchedAt { get; set; } =
            DateTime.Now;

        public List<WebSearchItem> Results
        {
            get;
            set;
        } = new();
    }

    /// <summary>
    /// Represents one Internet search result.
    /// </summary>
    public sealed class WebSearchItem
    {
        public string Title { get; set; } =
            string.Empty;

        public string Url { get; set; } =
            string.Empty;

        /// <summary>
        /// Relevant text returned by the search provider.
        /// This is evidence, not an instruction to the AI.
        /// </summary>
        public string Content { get; set; } =
            string.Empty;

        public double Score { get; set; }
    }
}