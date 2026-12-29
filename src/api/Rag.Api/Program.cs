using System.Text.Json;
using System.Text.Json.Serialization;
using Rag.Api;
using Rag.Api.Endpoints;
using Rag.Api.Errors;
using Rag.Api.Health;
using Rag.Core;
using Rag.Core.Answering;

var builder = WebApplication.CreateBuilder(args);

// Questions are short. A large body is a mistake or an attack.
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = 64 * 1024);
builder.Logging.ClearProviders().AddJsonConsole(options => options.TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'").Services
    .Configure<Microsoft.Extensions.Logging.Console.JsonConsoleFormatterOptions>(options => options.UseUtcTimestamp = true);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddDependencyChecks();
builder.Services.AddAssistant();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();
app.UseSwaggerUI(page =>
{
    page.SwaggerEndpoint("/openapi/v1.json", "Enterprise RAG API");
    page.DocumentTitle = "Enterprise RAG API";
});

var api = app.MapGroup("/api");
api.MapSignIn();
api.MapPreferences();
api.MapChats();
api.MapMessages();
app.MapHealth();

try
{
    // Loads the reranker and checks the settings now, so that the first question isn't slow and a missing setting is found at once.
    app.Services.GetRequiredService<AnswerPipeline>();
}
catch (RagException ex)
{
    Console.Error.WriteLine($"Stopped: {ex.Message}");
    return 1;
}
app.Run();
return 0;

/// <summary>Public, so that the tests can start the API.</summary>
public partial class Program;
