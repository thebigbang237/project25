using Game.Server;

if (args.Length > 0 && args[0] == "selftest")
{
    return await SelfTest.RunAsync();
}

var builder = WebApplication.CreateBuilder(args);
var settings = ServerSettings.FromEnvironment();
var lobby = new Lobby(settings);
var app = builder.Build();
ServerHost.Configure(app, lobby);
app.Run();
return 0;

public static class ServerHost
{
    /// <summary>Routes and the room clock. Shared by the real server and the self-test.</summary>
    public static void Configure(WebApplication app, Lobby lobby)
    {
        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(20) });

        app.MapGet("/health", () => Results.Json(new { ok = true, rooms = lobby.RoomCount, accounts = lobby.AccountCount }));

        app.Map("/ws", async context =>
        {
            if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode = 400; return; }
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            await Session.RunAsync(socket, lobby, context.RequestAborted);
        });

        var stopping = app.Lifetime.ApplicationStopping;
        _ = Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
            try { while (await timer.WaitForNextTickAsync(stopping)) lobby.TickAll(); }
            catch (OperationCanceledException) { }
        });
    }
}
