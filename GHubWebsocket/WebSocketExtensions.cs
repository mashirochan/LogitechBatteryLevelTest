using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

public static class WebSocketExtensions
{
    public static async Task SubscribeAsync(this ClientWebSocket client, string payloadPath, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new { msgId = "", verb = "SUBSCRIBE", path = payloadPath };

            var json = JsonSerializer.Serialize(payload);
            var bytes = Encoding.UTF8.GetBytes(json);

            await client.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
        }
        catch (WebSocketException ex)
        {
            Console.WriteLine($"Failed to subscribe to '{payloadPath}': {ex.Message}");
        }
    }

    public static async Task GetAsync(this ClientWebSocket client, string payloadPath, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new { msgId = "", verb = "GET", path = payloadPath };

            var json = JsonSerializer.Serialize(payload);
            var bytes = Encoding.UTF8.GetBytes(json);

            await client.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
        }
        catch (WebSocketException ex)
        {
            Console.WriteLine($"Failed to GET '{payloadPath}': {ex.Message}");
        }
    }
}