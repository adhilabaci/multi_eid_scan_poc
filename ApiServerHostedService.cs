using Microsoft.Extensions.Hosting;

public class ApiServerHostedService : IHostedService
{
    private readonly IHostApplicationLifetime _appLifetime;
    private CancellationTokenSource _cts;

    public ApiServerHostedService(IHostApplicationLifetime appLifetime)
    {
        _appLifetime = appLifetime;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        Task.Run(
            async () =>
            {
                try
                {
                    await ApiServer.StartApiAsync(_cts.Token);
                }
                catch (Exception ex)
                {
                    string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MultiEIDScan");
                    string filePath = Path.Combine(folderPath, "api_error.log");
                    File.AppendAllText(
                        filePath,
                        ex.ToString()
                    );
                    _appLifetime.StopApplication();
                }
            },
            cancellationToken
        );

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _cts?.Cancel();
        return Task.CompletedTask;
    }
}
