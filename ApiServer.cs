using api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Serialization; // Add this line
using System.Threading;
using System.Threading.Tasks;

public class ApiServer
{
    public static async Task StartApiAsync(CancellationToken token)
    {
        var builder = WebApplication.CreateBuilder();

        // ✅ Enable CORS
        builder.Services.AddCors(options =>
        {
            options.AddPolicy(
                "AllowElectronApp",
                policy =>
                    policy
                        .WithOrigins("http://localhost:5173", "http://localhost") // ✅ Allow Electron App (Fixed port 5173)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials()
            );
        });

        // ✅ Add required services for controllers & routing
        builder.Services.AddRouting();
        builder.Services.AddControllers(); // Uses controllers from ApiController.cs & WebSocketController.cs

        // ✅ Configure SQLite Database
        Database.ConfigureDatabase(builder.Services);
        builder.Services.AddControllersWithViews(); // Ensure MVC views are enabled
        
        // ✅ Register EIDReader as Singleton - initialized once at startup, reused for all requests
        builder.Services.AddSingleton<EIDReader>();
        
        builder.Services.AddScoped<EIDCardLogService>(); // ✅ Fix: Register EIDCardLogService
        builder.Services.AddScoped<EIDCardService>(); // ✅ Fix: Register EIDCardService
        builder.Services.AddScoped<AutoFillFieldsService>(); // ✅ Fix: Register EIDCardService
        builder.Services.AddScoped<ApiFieldsService>(); // ✅ Fix: Register EIDCardService

        var app = builder.Build();

        // ✅ Apply Database Migrations before starting the server
        Database.ApplyMigrations(app.Services);

        // ✅ Set the explicit port (5050) for API & WebSocket
        app.Urls.Add("http://localhost:5050");

        // Add license check middleware BEFORE other middleware
        app.Use(
            async (context, next) =>
            {
                bool isLicenseValid = ValidateLicense.ValidatedLicense();
                if (!isLicenseValid)
                {
                    var path = context.Request.Path.Value?.ToLower();
                    if (!path.StartsWith("/api/license"))
                    {
                        context.Response.StatusCode = 403;
                        await context.Response.WriteAsJsonAsync(
                            new
                            {
                                error = "Access denied. Please register the application first.",
                                code = "LICENSE_REQUIRED",
                            }
                        );
                        return;
                    }
                }
                await next();
            }
        );

        // ✅ Enable WebSockets support
        app.UseWebSockets();
        app.UseRouting();
        app.UseCors("AllowElectronApp");

        // Add authentication middleware to validate token from file
        app.Use(async (context, next) =>
        {
            if (context.WebSockets.IsWebSocketRequest)
            {
                // ✅ Skip auth middleware for WebSocket
                await next();
                return;
            }

            if (context.Request.Path == "/ws")
            {
                // ✅ Skip auth middleware for WebSocket
                await next();
                return;
            }

            var endpoint = context.GetEndpoint();
            var allowAnon = endpoint?.Metadata.GetMetadata<IAllowAnonymous>();

            if (allowAnon != null)
            {
                // Skip your custom auth
                await next();
                return;
            }

            var folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EIDLinkService");

            string tokenFilePath = Path.Combine(folderPath, "auth.token");
            string expectedToken = "";
            try
            {
                expectedToken = File.ReadAllText(tokenFilePath).Trim();
            }
            catch
            {
                File.WriteAllText(tokenFilePath, "randomtokenString");
                expectedToken = "randomtokenString";
            }

            var authHeader = context.Request.Headers["Authorization"].ToString();

            if (authHeader.StartsWith("Bearer "))
            {
                var receivedToken = authHeader.Substring("Bearer ".Length).Trim();
                if (receivedToken == expectedToken)
                {
                    //var tokenData = JsonSerializer.Deserialize<TokenData>(File.ReadAllText(tokenFilePath));
                    //if (DateTime.UtcNow > tokenData.Expiry)
                    //{
                    //    context.Response.StatusCode = 401;  // Token expired
                    //    await context.Response.WriteAsync("Token expired");
                    //    return;
                    //}
                    await next();
                    return;
                }
            }

            context.Response.StatusCode = 401; // Unauthorized
            await context.Response.WriteAsync("Unauthorized");
        });

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
        // In your WebSocket connection handling method
        app.Use(
            async (context, next) =>
            {
                var path = context.Request.Path.Value?.ToLower();
                if (context.WebSockets.IsWebSocketRequest)
                {
                    using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                    WebSocketHelper.AddConnection(webSocket);

                    try
                    {
                        var buffer = new byte[1024 * 4];
                        WebSocketReceiveResult result;

                        // Register token cancellation to close websocket
                        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                            token
                        );

                        try
                        {
                            while (!linkedCts.Token.IsCancellationRequested)
                            {
                                result = await webSocket.ReceiveAsync(
                                    new ArraySegment<byte>(buffer),
                                    linkedCts.Token
                                );

                                if (result.CloseStatus.HasValue)
                                    break;
                            }
                        }
                        catch (OperationCanceledException)
                        {
                            // Server is shutting down, force close the connection
                            await webSocket.CloseOutputAsync(
                                WebSocketCloseStatus.EndpointUnavailable,
                                "Server shutting down",
                                CancellationToken.None
                            );
                        }
                    }
                    finally
                    {
                        WebSocketHelper.RemoveConnection(webSocket);
                    }
                }
                else
                {
                    await next();
                }
            }
        );
        LoggerHelper.Log("🚀 API server running at http://localhost:5050");

        // IMPORTANT: THIS READY FLAG IS USED TO INDICATE THAT THE SERVER IS READY TO ACCEPT REQUESTS BY ELECTRON APP
        InfoLogger infoLogger = new InfoLogger(app.Services.GetRequiredService<ILogger<InfoLogger>>());
        infoLogger.StartAsync(token).GetAwaiter().GetResult();

        try
        {
            await app.RunAsync(token);
        }
        catch (OperationCanceledException)
        {
            LoggerHelper.Log("❌ API Server shutting down...");
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"❌ API Server error: {ex.Message}");
        }
        finally
        {
            // Ensure EIDReader is disposed when API server shuts down
            try
            {
                var reader = app.Services.GetService<EIDReader>();
                if (reader != null)
                {
                    LoggerHelper.Log("Disposing EIDReader on API server shutdown...");
                    reader.Dispose();
                }
            }
            catch (Exception ex)
            {
                LoggerHelper.Log($"Error disposing EIDReader on shutdown: {ex.Message}");
            }
        }
    }

    public static async Task StartLimitedApiAsync(CancellationToken cancellationToken)
    {
        var builder = WebApplication.CreateBuilder();

        // Add only license-related services
        builder
            .Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.DefaultIgnoreCondition =
                    JsonIgnoreCondition.WhenWritingNull;
            });

        var app = builder.Build();
        app.MapControllers();

        await app.RunAsync(cancellationToken);
    }
}
