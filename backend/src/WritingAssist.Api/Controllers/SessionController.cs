using System;
using Microsoft.AspNetCore.Mvc;
using WritingAssist.Core.Ab;
using WritingAssist.Core.Contracts;

namespace WritingAssist.Api.Controllers
{
    [ApiController]
    [Route("session")]
    public class SessionController : ControllerBase
    {
        private readonly ExperimentCatalog _catalog;
        private readonly ExperimentAssigner _assigner;

        public SessionController(ExperimentCatalog catalog, ExperimentAssigner assigner)
        {
            _catalog = catalog;
            _assigner = assigner;
        }

        [HttpGet]
        public ActionResult<SessionResponse> Get([FromQuery] string sessionId = null)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                sessionId = Guid.NewGuid().ToString("N");
            }

            var assignment = _assigner.Assign(sessionId, _catalog.UiLatencyDebounceMs);

            return new SessionResponse
            {
                SessionId = sessionId,
                Assignments = new[]
                {
                    assignment,
                },
            };
        }
    }
}
