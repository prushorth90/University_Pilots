namespace WritingAssist.Core.Contracts
{
    public class AssistDone
    {
        public string CorrelationId { get; set; } = string.Empty;
        public long? TimeToFirstTokenMs { get; set; }
        public long TimeToCompleteMs { get; set; }
    }
}
