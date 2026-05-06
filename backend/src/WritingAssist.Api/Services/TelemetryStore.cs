using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WritingAssist.Core.Contracts;

namespace WritingAssist.Api.Services
{
    public class TelemetryStore
    {
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _configuration;
        private readonly ILogger<TelemetryStore> _logger;
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

        public TelemetryStore(IWebHostEnvironment env, IConfiguration configuration, ILogger<TelemetryStore> logger)
        {
            _env = env;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task AppendAsync(TelemetryEvent evt)
        {
            if (evt == null)
            {
                return;
            }

            var logPath = _configuration["Telemetry:LogPath"];
            if (string.IsNullOrWhiteSpace(logPath))
            {
                logPath = "data/telemetry.jsonl";
            }

            var fullPath = ResolveRepoPath(logPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var json = JsonSerializer.Serialize(evt);

            await _gate.WaitAsync();
            try
            {
                await File.AppendAllTextAsync(fullPath, json + Environment.NewLine);
            }
            finally
            {
                _gate.Release();
            }
        }

        private string ResolveRepoPath(string path)
        {
            if (Path.IsPathRooted(path))
            {
                return path;
            }

            var current = new DirectoryInfo(_env.ContentRootPath);
            while (current != null)
            {
                var sln = Path.Combine(current.FullName, "WritingAssist.sln");
                var git = Path.Combine(current.FullName, ".git");

                if (File.Exists(sln) || Directory.Exists(git))
                {
                    return Path.Combine(current.FullName, path);
                }

                current = current.Parent;
            }

            return Path.Combine(_env.ContentRootPath, path);
        }
    }
}
