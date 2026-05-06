using System;
using System.Security.Cryptography;
using System.Text;

namespace WritingAssist.Core.Ab
{
    public class ExperimentAssigner
    {
        private readonly ExperimentCatalog _catalog;

        public ExperimentAssigner(ExperimentCatalog catalog)
        {
            _catalog = catalog;
        }

        public ExperimentAssignment Assign(string sessionId, ExperimentDefinition experiment)
        {
            var assignmentId = $"{experiment.ExperimentId}:{sessionId}";
            var bucket = HashToPercent(assignmentId);

            var variant = bucket < experiment.PercentVariantB ? "B" : "A";

            return new ExperimentAssignment
            {
                ExperimentId = experiment.ExperimentId,
                Variant = variant,
                AssignmentId = assignmentId,
                DebounceMs = _catalog.GetDebounceMs(variant),
            };
        }

        private static int HashToPercent(string input)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));

            // Use first 4 bytes as uint for determinism
            var value = BitConverter.ToUInt32(bytes, 0);
            return (int)(value % 100);
        }
    }
}
