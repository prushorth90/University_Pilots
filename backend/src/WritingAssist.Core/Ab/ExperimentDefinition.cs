namespace WritingAssist.Core.Ab
{
    public class ExperimentDefinition
    {
        public ExperimentDefinition(string experimentId, int percentVariantB)
        {
            ExperimentId = experimentId;
            PercentVariantB = percentVariantB;
        }

        public string ExperimentId { get; }

        // 0-100: how much traffic goes to variant B; remainder to A
        public int PercentVariantB { get; }
    }
}
