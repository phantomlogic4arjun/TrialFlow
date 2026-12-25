using Microsoft.Extensions.AI;
using OllamaSharp;

namespace TrialFlow.SddEngine.Providers.Ollama;

public static class OllamaChatClientFactory
{
    public static IChatClient Create(
        string model = "qwen3:8b",
        string endpoint = "http://localhost:11434")
    {
        var httpClient = new HttpClient
        {
            BaseAddress = new Uri(endpoint),
            Timeout = TimeSpan.FromMinutes(10)
        };

        return new OllamaApiClient(httpClient, model);
    }
}