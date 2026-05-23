using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public static class WebSocketHelper
{
    public static readonly HashSet<WebSocket> ActiveConnections = new HashSet<WebSocket>();

    public static async Task SendJsonMessage(string type, object payload)
    {
        var jsonMessage = new { type = type, payload = payload };

        string jsonString = JsonSerializer.Serialize(
            jsonMessage,
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false,
            }
        );

        await WebSocketManager.SendMessage(jsonString);
    }

    public static void AddConnection(WebSocket webSocket)
    {
        ActiveConnections.Add(webSocket);
    }

    public static void RemoveConnection(WebSocket webSocket)
    {
        ActiveConnections.Remove(webSocket);
    }
}
