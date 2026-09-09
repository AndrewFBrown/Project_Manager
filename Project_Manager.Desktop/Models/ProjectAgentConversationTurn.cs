using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Models
{
    /// <summary>
    /// Represents one completed user/assistant exchange
    /// retained by the new project agent.
    ///
    /// Tool-call results are intentionally not stored here.
    /// </summary>
    public sealed class ProjectAgentConversationTurn
    {
        public string UserMessage { get; set; } =
            string.Empty;

        public string AssistantMessage { get; set; } =
            string.Empty;
    }
}
