namespace WritingAssist.Core.Ab
{
    public class ExperimentAssignment
    {
        public string ExperimentId { get; set; } = string.Empty;
        public string Variant { get; set; } = string.Empty; // "A" or "B"
        public string AssignmentId { get; set; } = string.Empty;

        // For the demo experiment: UI debounce in milliseconds
        public int? DebounceMs { get; set; }
    }
}
