using System.Diagnostics;

namespace NammaKalugumalai.Api.Services;

public class WhatsAppBotHostedService : IHostedService, IDisposable
{
    private Process? _botProcess;
    private readonly ILogger<WhatsAppBotHostedService> _logger;
    private readonly IHostEnvironment _env;

    public WhatsAppBotHostedService(ILogger<WhatsAppBotHostedService> logger, IHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    private static string FindNodeExecutable()
    {
        var explicitPaths = new[]
        {
            @"D:\node\node\node.exe",
            @"C:\Program Files\nodejs\node.exe",
            @"C:\Program Files (x86)\nodejs\node.exe"
        };

        foreach (var path in explicitPaths)
        {
            if (File.Exists(path))
                return path;
        }

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var combined = Path.Combine(dir.Trim(), "node.exe");
            if (File.Exists(combined))
                return combined;
        }

        return @"D:\node\node\node.exe";
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Task.Run(() =>
        {
            try
            {
                var botPath = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "..", "WhatsAppBot"));
                if (!Directory.Exists(botPath))
                {
                    botPath = @"D:\NammaKalugumalai\WhatsAppBot";
                }

                var scriptPath = Path.Combine(botPath, "server.js");
                if (!File.Exists(scriptPath))
                {
                    _logger.LogWarning("⚠️ WhatsApp Bot script not found at {Path}", scriptPath);
                    return;
                }

                var nodeExe = FindNodeExecutable();

                var psi = new ProcessStartInfo
                {
                    FileName = nodeExe,
                    Arguments = "server.js",
                    WorkingDirectory = botPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                _botProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };

                _botProcess.OutputDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Data))
                        _logger.LogInformation("[WhatsAppBot] {Message}", e.Data);
                };

                _botProcess.ErrorDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Data))
                        _logger.LogWarning("[WhatsAppBot Error] {Message}", e.Data);
                };

                _botProcess.Exited += (s, e) =>
                {
                    _logger.LogWarning("⚠️ WhatsApp Bot process exited with code {Code}.", _botProcess?.ExitCode);
                };

                _botProcess.Start();
                _botProcess.BeginOutputReadLine();
                _botProcess.BeginErrorReadLine();

                _logger.LogInformation("🤖 WhatsApp Bot started via {NodePath} (PID: {Pid})", nodeExe, _botProcess.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to start WhatsApp Bot process.");
            }
        }, cancellationToken);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_botProcess != null && !_botProcess.HasExited)
            {
                _botProcess.Kill(entireProcessTree: true);
                _botProcess.WaitForExit(2000);
            }
        }
        catch { }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _botProcess?.Dispose();
    }
}