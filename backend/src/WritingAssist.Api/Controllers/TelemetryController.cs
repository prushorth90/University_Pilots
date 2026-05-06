using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using WritingAssist.Api.Services;
using WritingAssist.Core.Contracts;

namespace WritingAssist.Api.Controllers
{
    [ApiController]
    [Route("telemetry")]
    public class TelemetryController : ControllerBase
    {
        private readonly TelemetryStore _store;

        public TelemetryController(TelemetryStore store)
        {
            _store = store;
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] TelemetryEvent evt)
        {
            if (evt == null)
            {
                return BadRequest();
            }

            if (evt.Timestamp == default)
            {
                evt.Timestamp = DateTimeOffset.UtcNow;
            }

            await _store.AppendAsync(evt);
            return Ok();
        }
    }
}
