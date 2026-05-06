namespace WritingAssist.Core.Ab
{
    public class ExperimentCatalog
    {
        // Latency experiment: shorter debounce often feels faster, but may increase load.
        public ExperimentDefinition UiLatencyDebounceMs { get; } = new ExperimentDefinition(
            experimentId: "ui_latency_debounce_ms",
            percentVariantB: 50);

        public int GetDebounceMs(string variant)
        {
            return variant == "B" ? 200 : 500;
        }
    }
}
