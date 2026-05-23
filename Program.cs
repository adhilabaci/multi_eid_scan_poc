using AE.EmiratesId.IdCard;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using System;
using System.Diagnostics;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public class Program
{
    private static CancellationTokenSource cts;
    private static Task apiTask;

    public static async Task Main(string[] args)
    {
        TokenGenerator.GenerateAndSaveToken();
        var builder = Host.CreateDefaultBuilder(args)
            .UseWindowsService(options =>
            {
                options.ServiceName = "EIDLink";
            })
            .ConfigureServices(
                (hostContext, services) =>
                {
                    // Register services
                    Database.ConfigureDatabase(services);
                    
                    // ✅ Register EIDReader as transient as multiple instances for multiple readers
                    services.AddTransient<EIDReader>();
                    services.AddTransient<CardReader>();
                    services.AddTransient<Toolkit>();
                    
                    services.AddHostedService<ApiServerHostedService>();
                    services.AddHostedService<SmartCardMonitorCardReaderService>();

                    //services.AddTransient<SmartCardMonitor>();
                    services.AddTransient<Func<string, SmartCardMonitor>>(provider => readerName =>
                    {
                        return ActivatorUtilities.CreateInstance<SmartCardMonitor>(provider, readerName);
                    });

                    services.AddScoped<EIDCardLogService>();
                    services.AddScoped<EIDCardService>();
                    services.AddScoped<AutoFillFieldsService>();
                    services.AddScoped<ApiFieldsService>();
                }
            );

        var host = builder.Build();
        cts = new CancellationTokenSource();

        // Apply migrations before starting the host to ensure the database exists and is ready
        Database.ApplyMigrations(host.Services);

        try
        {
            await host.RunAsync(cts.Token);
        }
        catch (Exception ex)
        {
            // Log the error
            string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MultiEIDScan");
            string filePath = Path.Combine(folderPath, "error.log");
            File.AppendAllText(filePath, ex.ToString());
            throw;
        }
        finally
        {
            // Let the Host dispose the IServiceProvider and registered services.
            LoggerHelper.Log("Host stopped. Service lifetimes will be disposed by the host.");
        }
    }

    private static async Task ShutdownApplication()
    {
        try
        {
            if (WebSocketHelper.ActiveConnections.Any())
            {
                foreach (var connection in WebSocketHelper.ActiveConnections)
                {
                    await connection.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Server shutting down",
                        CancellationToken.None
                    );
                }
            }
            cts?.Cancel();
            await Task.Delay(500);
        }
        catch (Exception ex)
        {
            string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MultiEIDScan");
            string filePath = Path.Combine(folderPath, "error.log");
            File.AppendAllText(filePath, ex.ToString());
        }
    }
}
