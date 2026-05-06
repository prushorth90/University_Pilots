using System;

namespace WritingAssist.Core.Contracts
{
    public class TelemetryEvent
    {
        public DateTimeOffset Timestamp { get; set; }
        public string EventName { get; set; } = string.Empty;

        public string SessionId { get; set; } = string.Empty;
        public string CorrelationId { get; set; } = string.Empty;

        public string? ExperimentId { get; set; }
        public string? Variant { get; set; }
        public string? AssignmentId { get; set; }

        public string? Action { get; set; }

        public int? TextLength { get; set; }
        public int? SuggestionLength { get; set; }

        public long? TimeToFirstTokenMs { get; set; }
        public long? TimeToCompleteMs { get; set; }

        public string? ErrorType { get; set; }

        public static TelemetryEvent AssistStart(AssistRequest request, DateTimeOffset now)
        {
            return new TelemetryEvent
            {
                Timestamp = now,
                EventName = "assist_start",
                SessionId = request.SessionId,
                CorrelationId = request.CorrelationId,
                ExperimentId = request.ExperimentId,
                Variant = request.Variant,
                AssignmentId = request.AssignmentId,
                Action = request.Action.ToString(),
                TextLength = request.Text?.Length,
            };
        }

        public static TelemetryEvent FirstToken(AssistRequest request, DateTimeOffset now, long timeToFirstTokenMs)
        {
            return new TelemetryEvent
            {
                Timestamp = now,
                EventName = "assist_first_token",
                SessionId = request.SessionId,
                CorrelationId = request.CorrelationId,
                ExperimentId = request.ExperimentId,
                Variant = request.Variant,
                AssignmentId = request.AssignmentId,
                Action = request.Action.ToString(),
                TimeToFirstTokenMs = timeToFirstTokenMs,
            };
        }

        public static TelemetryEvent AssistComplete(AssistRequest request, DateTimeOffset now, long? timeToFirstTokenMs, long timeToCompleteMs)
        {
            return new TelemetryEvent
            {
                Timestamp = now,
                EventName = "assist_complete",
                SessionId = request.SessionId,
                CorrelationId = request.CorrelationId,
                ExperimentId = request.ExperimentId,
                Variant = request.Variant,
                AssignmentId = request.AssignmentId,
                Action = request.Action.ToString(),
                TimeToFirstTokenMs = timeToFirstTokenMs,
                TimeToCompleteMs = timeToCompleteMs,
            };
        }

        public static TelemetryEvent AssistCanceled(AssistRequest request, DateTimeOffset now)
        {
            return new TelemetryEvent
            {
                Timestamp = now,
                EventName = "assist_canceled",
                SessionId = request.SessionId,
                CorrelationId = request.CorrelationId,
                ExperimentId = request.ExperimentId,
                Variant = request.Variant,
                AssignmentId = request.AssignmentId,
                Action = request.Action.ToString(),
            };
        }

        public static TelemetryEvent AssistError(AssistRequest request, DateTimeOffset now, string errorType)
        {
            return new TelemetryEvent
            {
                Timestamp = now,
                EventName = "assist_error",
                SessionId = request.SessionId,
                CorrelationId = request.CorrelationId,
                ExperimentId = request.ExperimentId,
                Variant = request.Variant,
                AssignmentId = request.AssignmentId,
                Action = request.Action.ToString(),
                ErrorType = errorType,
            };
        }
    }
}
