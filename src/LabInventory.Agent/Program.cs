using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

var apiKey = config["Anthropic:ApiKey"];
AnthropicClient claude = string.IsNullOrWhiteSpace(apiKey) ? new() : new() { ApiKey = apiKey };

using var inventoryApi = new HttpClient
{
    BaseAddress = new Uri(config["Api:BaseUrl"] ?? "http://localhost:5247"),
};

var model = config["Anthropic:Model"] ?? "claude-haiku-5-5";

Console.WriteLine($"Agente de inventario ({model}). API: {inventoryApi.BaseAddress}");
Console.WriteLine("Escribí una pregunta (línea vacía para salir).");

while (true)
{
    Console.Write("> ");
    var question = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(question))
    {
        break;
    }

    var stopwatch = System.Diagnostics.Stopwatch.StartNew();


    try
    {
    var response = await claude.Messages.Create(new Anthropic.Models.Messages.MessageCreateParams
    {
        Model = model,
        MaxTokens = 16000,
        OutputConfig = new Anthropic.Models.Messages.OutputConfig { Effort = Effort.Medium },
        Messages = [new UserMessageParam { Content = question }],
    });

    stopwatch.Stop();

    foreach (var block in response.Content)
    {
        if (block.TryPickText(out var text))
        {
            Console.WriteLine(text.Text);
        }
    }

    var cost = response.Usage.InputTokens * 0.10m / 1_000_000 + response.Usage.OutputTokens * 0.50m / 1_000_000;

        Console.WriteLine(FormattableString.Invariant(
        $"[{response.Model} | {response.StopReason} | in {response.Usage.InputTokens} / out {response.Usage.OutputTokens} tokens | {stopwatch.ElapsedMilliseconds} ms | USD {cost:F6}]"));

    }
    catch(AnthropicApiException ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }catch(AnthropicIOException ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }

}

public partial class Program;
