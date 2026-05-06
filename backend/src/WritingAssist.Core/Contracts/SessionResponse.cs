using WritingAssist.Core.Ab;

namespace WritingAssist.Core.Contracts
{
    public class SessionResponse
    {
        public string SessionId { get; set; } = string.Empty;
        public ExperimentAssignment[] Assignments { get; set; } = new ExperimentAssignment[0];
    }
}
