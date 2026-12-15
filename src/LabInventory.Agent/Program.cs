using Anthropic;
using Microsoft.Extensions.Configuration;

// Configuración: user-secrets (solo en tu máquina) y variables de entorno (CI, otros entornos).
//   dotnet user-secrets set "Anthropic:ApiKey" "<tu clave>"     (opcional si usás `ant auth login`)
//   dotnet user-secrets set "Api:BaseUrl" "http://localhost:5247"
var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

// Sin clave configurada, el SDK busca la credencial solo: ANTHROPIC_API_KEY, o la sesión de `ant auth login`.
var apiKey = config["Anthropic:ApiKey"];
AnthropicClient claude = string.IsNullOrWhiteSpace(apiKey) ? new() : new() { ApiKey = apiKey };

// El agente nunca toca la base: todo pasa por la API de inventario, que es donde viven las reglas.
using var inventoryApi = new HttpClient
{
    BaseAddress = new Uri(config["Api:BaseUrl"] ?? "http://localhost:5247"),
};

var model = config["Anthropic:Model"] ?? "claude-opus-5-5";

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

    // TODO (Gastón): el loop de tool calling.
    Console.WriteLine("(todavía no hay agente)");
}

public partial class Program;
