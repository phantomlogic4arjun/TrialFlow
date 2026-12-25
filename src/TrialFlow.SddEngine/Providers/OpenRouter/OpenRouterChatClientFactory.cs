using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;

namespace TrialFlow.SddEngine.Providers.OpenRouter;

public static class OpenRouterChatClientFactory
{
    public static IChatClient Create(
        string model = "anthropic/claude-sonnet-5.6")
    {
        var apiKey = Environment.GetEnvironmentVariable(
            "OPENROUTER_API_KEY")?.Trim();

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "OPENROUTER_API_KEY environment variable is missing.");
        }

        var client = new ChatClient(
            model: model,
            credential: new ApiKeyCredential(apiKey),
            options: new OpenAIClientOptions
            {
                Endpoint = new Uri("https://openrouter.ai/api/v1")
            });

        return client.AsIChatClient();
    }
}
