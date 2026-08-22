using System.Diagnostics;
using System.Runtime.InteropServices;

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
        // Linux / Docker: Node is globally installed in PATH
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return "node";
        }

        // Windows local development fallbacks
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

        return "node";
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Task.Run(() =>
        {
            try
            {
                // 1. Production Docker path: /app/WhatsAppBot
                var botPath = Path.Combine(_env.ContentRootPath, "WhatsAppBot");

                // 2. Local Visual Studio path: ../WhatsAppBot
                if (!Directory.Exists(botPath))
                {
                    botPath = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "..", "WhatsAppBot"));
                }

                // 3. Fallback path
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

                _logger.LogInformation("🤖 WhatsApp Bot started via {NodePath} (PID: {Pid}) in {BotPath}", nodeExe, _botProcess.Id, botPath);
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