using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Clerkwell.Connector;
using Clerkwell.Data;
using Clerkwell.Mail;
using Clerkwell.Services;

// The connector Claude Desktop starts to reach Clerkwell. It talks over stdin and stdout, so nothing
// else may be written to stdout: logs go to stderr.
var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddSingleton(_ => LocalStore.OpenDefault());
builder.Services.AddSingleton<ISecretStore>(_ => OperatingSystem.IsWindows() ? new WindowsSecretStore() : new MemorySecretStore());
builder.Services.AddSingleton(sp => new MailService(sp.GetRequiredService<LocalStore>(), sp.GetRequiredService<ISecretStore>()));
builder.Services.AddSingleton(sp => new AssistantDocuments(sp.GetRequiredService<LocalStore>()));
builder.Services.AddSingleton(sp => new AssistantTasks(sp.GetRequiredService<LocalStore>()));
builder.Services.AddSingleton(sp => new AssistantPlanner(sp.GetRequiredService<LocalStore>()));
builder.Services.AddSingleton(sp => new AssistantBusiness(sp.GetRequiredService<LocalStore>()));
builder.Services.AddSingleton(sp => new AssistantPa(sp.GetRequiredService<LocalStore>()));
builder.Services.AddSingleton(sp => new AssistantTools(sp.GetRequiredService<LocalStore>(), sp.GetRequiredService<MailService>()));

builder.Services
    .AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation { Name = "clerkwell", Title = "Clerkwell", Version = "1.0.0" };
        options.ServerInstructions = Instructions.Text;
    })
    .WithStdioServerTransport()
    .WithTools<MailTools>()
    .WithTools<DocumentTools>()
    .WithTools<TaskTools>()
    .WithTools<PlannerTools>()
    .WithTools<BusinessTools>()
    .WithTools<PaTools>();

await builder.Build().RunAsync();
