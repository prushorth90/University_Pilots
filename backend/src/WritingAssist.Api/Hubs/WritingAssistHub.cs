using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using WritingAssist.Api.Services;
using WritingAssist.Core.Contracts;

namespace WritingAssist.Api.Hubs
{
    public class WritingAssistHub : Hub
    {
        private readonly IAiWriter _aiWriter;
        private readonly TelemetryStore _telemetry;
        private readonly ILogger<WritingAssistHub> _logger;

        public WritingAssistHub(IAiWriter aiWriter, TelemetryStore telemetry, ILogger<WritingAssistHub> logger)
        {
            _aiWriter = aiWriter;
            _telemetry = telemetry;
            _logger = logger;
        }

        public async Task StartAssist(AssistRequest request)
        {
            if (request == null)
            {
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            long? timeToFirstTokenMs = null;

            var cancellationToken = Context.ConnectionAborted;

            try
            {
                _logger.LogInformation("assist_start sessionId={SessionId} correlationId={CorrelationId} action={Action}", request.SessionId, request.CorrelationId, request.Action);

                await _telemetry.AppendAsync(TelemetryEvent.AssistStart(request, DateTimeOffset.UtcNow));

                await foreach (var chunk in _aiWriter.StreamAsync(request, cancellationToken))
                {
                    if (!timeToFirstTokenMs.HasValue)
                    {
                        timeToFirstTokenMs = stopwatch.ElapsedMilliseconds;
                        await _telemetry.AppendAsync(TelemetryEvent.FirstToken(request, DateTimeOffset.UtcNow, timeToFirstTokenMs.Value));
                    }

                    await Clients.Caller.SendAsync("aiChunk", new AssistChunk
                    {
                        CorrelationId = request.CorrelationId,
                        Chunk = chunk,
                    }, cancellationToken);
                }

                var totalMs = stopwatch.ElapsedMilliseconds;

                await Clients.Caller.SendAsync("aiDone", new AssistDone
                {
                    CorrelationId = request.CorrelationId,
                    TimeToFirstTokenMs = timeToFirstTokenMs,
                    TimeToCompleteMs = totalMs,
                }, cancellationToken);

                await _telemetry.AppendAsync(TelemetryEvent.AssistComplete(request, DateTimeOffset.UtcNow, timeToFirstTokenMs, totalMs));
            }
            catch (OperationCanceledException)
            {
                await _telemetry.AppendAsync(TelemetryEvent.AssistCanceled(request, DateTimeOffset.UtcNow));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "assist_error sessionId={SessionId} correlationId={CorrelationId}", request.SessionId, request.CorrelationId);
                await _telemetry.AppendAsync(TelemetryEvent.AssistError(request, DateTimeOffset.UtcNow, ex.GetType().Name));

                await Clients.Caller.SendAsync("aiError", new AssistError
                {
                    CorrelationId = request.CorrelationId,
                    ErrorType = ex.GetType().Name,
                    Message = ex.Message,
                }, cancellationToken);
            }
        }
    }
}
