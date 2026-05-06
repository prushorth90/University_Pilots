namespace WritingAssist.Core.Contracts
{
    public class AssistError
    {
        public string CorrelationId { get; set; } = string.Empty;
        public string ErrorType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
