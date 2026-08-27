using System;
using System.Collections.Generic;

namespace Project_Manager.Desktop.Models
{
    public class ParsedDailyReport
    {
        public string SheetName { get; set; } = string.Empty;

        public ReportHeader Header { get; set; } = new();

        public List<ProgressItem> ProgressItems { get; set; } = new();

        public List<EquipmentItem> Equipment { get; set; } = new();

        public List<PersonnelItem> Personnel { get; set; } = new();

        public List<ActivityItem> Activities { get; set; } = new();

        public ReportTotals Totals { get; set; } = new();
    }
}