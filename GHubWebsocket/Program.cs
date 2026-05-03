using GHubWebsocket;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Websocket.Client;
using Websocket.Client.Exceptions;

public class Program
{
    private const string WEBSOCKET_URI = "ws://localhost:9010";

    public static async Task Main()
    {
        using var client = CreateGHubWebSocketClient(WEBSOCKET_URI);

        client.MessageReceived.Subscribe(msg => ParseSocketMsg(msg, client));
        client.ErrorReconnectTimeout = TimeSpan.FromMilliseconds(500);
        client.ReconnectTimeout = null;

        // Connect to GHub WebSocket server
        Console.WriteLine($"Connecting to GHub WebSocket server at {WEBSOCKET_URI}...");
        try
        {
            await client.Start();
            Console.WriteLine("Connected to GHub WebSocket server!");
        }
        catch (WebsocketException ex)
        {
            Console.WriteLine($"Failed to connect to GHub WebSocket server: {ex.Message}");
            return;
        }

        // Subscribe to device state changes
        Console.WriteLine("Subscribing to device state changes...");
        client.Send(JsonSerializer.Serialize(new
        {
            msgId = "",
            verb = "SUBSCRIBE",
            path = "/devices/state/changed"
        }));
        Console.WriteLine("Subscribed to device state changes!");

        // Subscribe to battery state changes
        Console.WriteLine("Subscribing to battery state changes...");
        client.Send(JsonSerializer.Serialize(new
        {
            msgId = "",
            verb = "SUBSCRIBE",
            path = "/battery/state/changed"
        }));
        Console.WriteLine("Subscribed to battery state changes!");

        // Get initial device list
        Console.WriteLine("Requesting device list...");
        client.Send(JsonSerializer.Serialize(new
        {
            msgId = "",
            verb = "GET",
            path = "/devices/list"
        }));

        Console.WriteLine("Listening for messages... Press ENTER to exit.");
        Console.ReadLine();
    }

    private static WebsocketClient CreateGHubWebSocketClient(string uri)
    {
        var url = new Uri(uri);

        var factory = new Func<ClientWebSocket>(() =>
        {
            var client = new ClientWebSocket();
            client.Options.UseDefaultCredentials = false;
            client.Options.SetRequestHeader("Origin", "file://");
            client.Options.SetRequestHeader("Pragma", "no-cache");
            client.Options.SetRequestHeader("Cache-Control", "no-cache");
            client.Options.SetRequestHeader("Sec-WebSocket-Extensions", "permessage-deflate; client_max_window_bits");
            client.Options.SetRequestHeader("Sec-WebSocket-Protocol", "json");
            client.Options.AddSubProtocol("json");
            return client;
        });

        return new WebsocketClient(url, factory);
    }

    private static void ParseSocketMsg(ResponseMessage msg, WebsocketClient client)
    {
        Console.WriteLine("Socket message received, parsing...");

        var gHubMsg = JsonSerializer.Deserialize<GHubMessage>(msg.Text!, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (gHubMsg == null)
        {
            Console.WriteLine("Failed to parse message:");
            Console.WriteLine(msg.Text);
            return;
        }


        Console.WriteLine(msg);

        var fileName = $"msg_{gHubMsg.MsgId}.json";

        Console.WriteLine($"Writing to {fileName}...");
        File.AppendAllText(fileName, msg + Environment.NewLine);

        switch (gHubMsg.Path)
        {
            case "/devices/list":
                {
                    ParseDeviceList(gHubMsg.Payload, client);
                    break;
                }
            case "/battery/state/changed":
            case { } when Regex.IsMatch(gHubMsg.Path, @"^/battery/dev[0-9a-zA-Z]+/state$"):
                {
                    Console.WriteLine(gHubMsg.Path);
                    ParseBatteryUpdate(gHubMsg.Payload);
                    break;
                }
            default: break;
        }
    }

    private static void ParseDeviceList(JsonObject? payload, WebsocketClient client)
    {
        Console.WriteLine("Parsing device list payload...");

        if (payload == null)
        {
            Console.WriteLine("Received null payload for device list\n----------");
            return;
        }

        try
        {
            var deviceInfos = payload["deviceInfos"] as JsonArray;

            if (deviceInfos == null)
            {
                Console.WriteLine("deviceInfos is missing or not an array");
                return;
            }

            foreach (var deviceNode in deviceInfos)
            {
                if (deviceNode is not JsonObject device)
                    continue;

                if (!Enum.TryParse(deviceNode["deviceType"]!.ToString(), true, out LogitechDeviceType deviceType))
                {
                    deviceType = LogitechDeviceType.Mouse;
                }

                string deviceId = deviceNode["id"]!.ToString();

                Console.WriteLine($"Sending GET request for '/battery/{deviceId}/state'...");
                client.Send(JsonSerializer.Serialize(new
                {
                    msgId = "",
                    verb = "GET",
                    path = $"/battery/{deviceId}/state"
                }));
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error parsing device list: {ex.Message}");
            return;
        }
    }

    private static void ParseBatteryUpdate(JsonObject? payload)
    {
        Console.WriteLine("Parsing battery update payload...");

        if (payload == null)
        {
            Console.WriteLine("Received null payload for battery update\n----------");
            return;
        }

        try
        {
            var deviceId = payload["deviceId"]?.GetValue<string>();
            var percentage = payload["percentage"]?.GetValue<int>();
            var charging = payload["charging"]?.GetValue<bool>();
            var mileage = payload["mileage"]?.GetValue<double>();

            var powerStatus = charging!.Value
                ? LogitechPowerSupplyStatus.POWER_SUPPLY_STATUS_CHARGING
                : LogitechPowerSupplyStatus.POWER_SUPPLY_STATUS_NOT_CHARGING;

            var fileName = $"battery_state_{deviceId}.txt";
            var line = $"{DateTime.Now:O} | {percentage}% | Charging: {charging} | Mileage: {mileage}";

            Console.WriteLine($"Writing to {fileName}...");
            File.AppendAllText(fileName, line + Environment.NewLine);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to parse battery update: {ex.Message}");
        }
    }
}