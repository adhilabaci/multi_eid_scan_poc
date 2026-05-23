using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

public class PostingToEndpointHandler
{
    private static readonly HttpClient client = new HttpClient();
    private readonly ApplicationDbContext _context;

    public PostingToEndpointHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> PostJsonToEndpoint(string json)
    {
        string? endpoint = null;
        string responseContent = "";
        bool isSuccess = false;

        try
        {
            endpoint = WindowsRegistryHelper.GetRegistryValue("API_ENDPOINT_URL").ToString();
            // Prepare and send the HTTP request
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            LoggerHelper.Log($"Posting to endpoint: {endpoint}");
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await client.PostAsync(endpoint, content, cts.Token);

            // Check if the request was successful
            responseContent = await response.Content.ReadAsStringAsync();
            isSuccess = response.IsSuccessStatusCode;

            if (isSuccess)
            {
                LoggerHelper.Log("Successfully posted to endpoint");
                LoggerHelper.Log($"Response: {responseContent}");
            }
            else
            {
                LoggerHelper.Log($"Failed to post. Status: {response.StatusCode}");
                LoggerHelper.Log($"Error: {responseContent}");
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Log($"Error posting to endpoint: {ex.Message}");
            responseContent = ex.Message;
            isSuccess = false;
        }
        finally
        {
            // Log the result
            var log = new PostingResultLogs
            {
                PostedEndpoint = endpoint ?? "Unknown",
                PostedData = json,
                ResponseStatus = isSuccess,
                ServerResponse = responseContent,
            };

            // Get total count of logs
            var totalLogs = await _context.PostingResultLogs.CountAsync();

            // If more than 250 logs exist, delete the oldest ones
            if (totalLogs >= 1000)
            {
                var logsToDelete = await _context
                    .PostingResultLogs.OrderBy(l => l.PostedTime)
                    .Take(totalLogs - 249)
                    .ToListAsync();

                _context.PostingResultLogs.RemoveRange(logsToDelete);
            }

            await _context.PostingResultLogs.AddAsync(log);
            await _context.SaveChangesAsync();
        }

        return isSuccess;
    }
}
