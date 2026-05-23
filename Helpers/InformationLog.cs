public class InfoLogger : IHostedService
{
    private readonly ILogger<InfoLogger> _logger;

    public InfoLogger(ILogger<InfoLogger> logger)
    {
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Your initialization logic...
        _logger.LogInformation("Ready"); // <- This is the message Electron can watch for
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping service.");
        return Task.CompletedTask;
    }
}