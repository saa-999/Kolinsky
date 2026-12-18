using System.Reflection;
using Kolinsky.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

// stdout carries the MCP messages, so every log line goes to stderr.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

var version = Assembly.GetExecutingAssembly()
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

builder.Services.AddSingleton<AppConnection>();
builder.Services
    .AddMcpServer(o => o.ServerInfo = new() { Name = "kolinsky", Title = "Kolinsky", Version = version })
    .WithStdioServerTransport()
    .WithTools<KolinskyTools>();

await builder.Build().RunAsync();
