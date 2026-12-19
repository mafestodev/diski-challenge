using DiskiChallenge.Core.Repositories;
using DiskiChallenge.Core.Rounds;
using DiskiChallenge.API.Realtime;
using DiskiChallenge.Core.Persistence;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using DiskiChallenge.Core.Services;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddSingleton<IRoomNotifier, SignalRRoomNotifier>();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var connectionString = builder.Configuration.GetConnectionString("QuizDatabase")
    ?? (Environment.GetEnvironmentVariable("DATABASE_URL") is { Length: > 0 } databaseUrl
        ? BuildNpgsqlConnectionString(databaseUrl)
        : null)
    ?? throw new InvalidOperationException(
        "Configure ConnectionStrings:QuizDatabase or DATABASE_URL.");
builder.Services.AddDbContext<QuizDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<CreateRoom>();
builder.Services.AddScoped<StartSoloGame>();
builder.Services.AddScoped<JoinRoom>();
builder.Services.AddScoped<GetLobby>();
builder.Services.AddScoped<IRoundRepository, RoundRepository>();
builder.Services.AddScoped<StartRound>();
builder.Services.AddScoped<IGuessRepository, GuessRepository>();
builder.Services.AddScoped<SubmitGuess>();
builder.Services.AddScoped<ReplayGame>();

// Validate the packaged bank before accepting requests.
_ = QuestionBanks.Current;
var app = builder.Build();

if (string.Equals(Environment.GetEnvironmentVariable("RUN_MIGRATIONS"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var database = scope.ServiceProvider.GetRequiredService<QuizDbContext>();
    await database.Database.MigrateAsync();
}

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PORT")))
{
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapHub<LobbyHub>("/hubs/lobby");
app.MapFallbackToFile("index.html");
app.Run();

static string BuildNpgsqlConnectionString(string databaseUrl)
{
    var uri = new Uri(databaseUrl);
    var userInfo = uri.UserInfo.Split(':', 2);
    return new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.IsDefaultPort ? 5432 : uri.Port,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty
    }.ConnectionString;
}
