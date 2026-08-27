using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    public sealed class ProgressChangeExplanation
    {
        public bool Found { get; set; }

        public string PreviousDate { get; set; } =
            string.Empty;

        public string CurrentDate { get; set; } =
            string.Empty;

        public double PreviousProgress { get; set; }

        public double CurrentProgress { get; set; }

        public double ProgressChange { get; set; }

        public double PreviousEarnedValue { get; set; }

        public double CurrentEarnedValue { get; set; }

        public double EarnedValueChange { get; set; }

        public double PreviousContractValue { get; set; }

        public double CurrentContractValue { get; set; }

        public double ContractValueChange { get; set; }

        public bool ScopeIncreased =>
            ContractValueChange > 0;

        public bool EarnedValueIncreased =>
            EarnedValueChange > 0;

        public List<ProgressChangeDriver> Drivers
        {
            get;
            set;
        } = new();
    }
}
