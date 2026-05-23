using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public static class WebSocketManager
{
    private static readonly HashSet<WebSocket> _sockets = new HashSet<WebSocket>();

    public static void AddWebSocket(WebSocket webSocket)
    {
        lock (_sockets)
        {
            _sockets.Add(webSocket);
        }
    }

    public static void RemoveWebSocket(WebSocket webSocket)
    {
        lock (_sockets)
        {
            _sockets.Remove(webSocket);
        }
    }

    public static async Task SendMessage(string message)
    {
        byte[] buffer = Encoding.UTF8.GetBytes(message);
        List<WebSocket> closedSockets = new List<WebSocket>();

        List<WebSocket> socketsCopy;
        lock (_sockets)
        {
            socketsCopy = new List<WebSocket>(_sockets);
        }

        foreach (var socket in socketsCopy)
        {
            if (socket.State == WebSocketState.Open)
            {
                try
                {
                    await socket.SendAsync(new ArraySegment<byte>(buffer, 0, buffer.Length),
                                           WebSocketMessageType.Text,
                                           true,
                                           CancellationToken.None);
                }
                catch (Exception ex)
                {
                    LoggerHelper.Log($"⚠️ Error sending WebSocket message: {ex.Message}");
                    closedSockets.Add(socket);
                }
            }
            else
            {
                closedSockets.Add(socket);
            }
        }

        lock (_sockets)
        {
            foreach (var closedSocket in closedSockets)
            {
                _sockets.Remove(closedSocket);
            }
        }
    }
}
