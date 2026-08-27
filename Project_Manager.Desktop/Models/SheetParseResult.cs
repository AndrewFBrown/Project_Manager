using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public class SheetParseResult
    {
        public string SheetName { get; set; } = string.Empty;

        public ParsedDailyReport? Report { get; set; }

        public string? ParseError { get; set; }

        public bool Success =>
            Report != null &&
            string.IsNullOrWhiteSpace(ParseError);
    }
}