using System.Collections.Generic;
using System.Threading;
using WritingAssist.Core.Contracts;

namespace WritingAssist.Api.Services
{
    public interface IAiWriter
    {
        IAsyncEnumerable<string> StreamAsync(AssistRequest request, CancellationToken cancellationToken);
    }
}
