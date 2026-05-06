using System;

namespace WritingAssist.Core.Contracts
{
    public class AssistRequest
    {
        public string SessionId { get; set; } = string.Empty;
        public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
        public AssistAction Action { get; set; } = AssistAction.Rewrite;
        public string Text { get; set; } = string.Empty;

        public string? ExperimentId { get; set; }
        public string? Variant { get; set; }
        public string? AssignmentId { get; set; }
    }
}
