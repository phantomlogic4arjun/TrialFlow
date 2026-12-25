using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using TrialFlow.SddEngine.Agents.Developer;

namespace TrialFlow.UnitTests;

public class DeveloperAgentTests
{
    private const string RepositoryContext = """
        ===== src/A.cs =====
        namespace Example;

        public class A
        {
            public int Value { get; set; }
        }
        """;

    [Fact]
    public async Task DevelopAsync_UsesOneCallAndReturnsProposedChanges()
    {
        var client = new ScriptedChatClient(
            """
            {
              "Summary": "Add a name property.",
              "Changes": [
                {
                  "FilePath": "src/A.cs",
                  "Action": "Modify",
                  "Content": "namespace Example; public class A { public int Value { get; set; } public string Name { get; set; } = string.Empty; }",
                  "Reason": "Add the requested property."
                }
              ],
              "ImplementationNotes": [],
              "UnresolvedIssues": [],
              "RequiresEfMigration": false
            }
            """);

        var agent = new DeveloperAgent(client);

        var result = await agent.DevelopAsync(
            "Add a name property.",
            RepositoryContext);

        Assert.True(result.Completed);
        Assert.Single(result.Changes);
        Assert.Empty(result.ValidationErrors);
        Assert.Empty(result.UnresolvedIssues);
        Assert.Single(client.Requests);
        Assert.Contains("Add a name property.", client.Requests[0]);
        Assert.Contains("public int Value", client.Requests[0]);
        Assert.NotNull(client.Options?.ResponseFormat);
        Assert.Equal(0, client.Options?.Temperature);
    }

    [Fact]
    public async Task DevelopAsync_RejectsPathsOutsideRepository()
    {
        var client = new ScriptedChatClient(
            """
            {
              "Summary": "Add a file.",
              "Changes": [
                {
                  "FilePath": "../outside.cs",
                  "Action": "Create",
                  "Content": "public class Outside {}",
                  "Reason": "Test path validation."
                }
              ],
              "ImplementationNotes": [],
              "UnresolvedIssues": [],
              "RequiresEfMigration": false
            }
            """);

        var agent = new DeveloperAgent(client);

        var result = await agent.DevelopAsync(
            "Add a file.",
            RepositoryContext);

        Assert.False(result.Completed);
        Assert.Contains(result.ValidationErrors, error =>
            error.Contains("Unsafe or empty repository path", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DevelopAsync_ReportsUnresolvedIssues()
    {
        var client = new ScriptedChatClient(
            """
            {
              "Summary": "Implementation blocked.",
              "Changes": [
                {
                  "FilePath": "src/A.cs",
                  "Action": "Modify",
                  "Content": "namespace Example; public class A {}",
                  "Reason": "Proposed change."
                }
              ],
              "ImplementationNotes": [],
              "UnresolvedIssues": ["Required business rule is unclear."],
              "RequiresEfMigration": false
            }
            """);

        var agent = new DeveloperAgent(client);

        var result = await agent.DevelopAsync(
            "Change A.",
            RepositoryContext);

        Assert.False(result.Completed);
        Assert.Contains("Required business rule is unclear.", result.UnresolvedIssues);
    }

    private sealed class ScriptedChatClient(string responseText) : IChatClient
    {
        public List<string> Requests { get; } = [];

        public ChatOptions? Options { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Options = options;
            Requests.Add(string.Join(
                "\n",
                messages.Select(message => message.Text)));

            return Task.FromResult(
                new ChatResponse(
                    new ChatMessage(ChatRole.Assistant, responseText)));
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            yield break;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
