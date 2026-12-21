using System;
using System.ClientModel;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using Soenneker.Maf.Dtos.Options;
using Soenneker.Maf.Pool.Abstract;

namespace Soenneker.Maf.Pool.OpenAI;

/// <summary>
/// Provides OpenAI-specific registration extensions for <see cref="IMafPool"/>, enabling integration via Microsoft Agent Framework.
/// </summary>
public static class MafPoolOpenAIExtension
{
    /// <summary>
    /// Registers an OpenAI model in the agent pool with optional rate/token limits.
    /// </summary>
    /// <param name="pool">Pool that supplies the reusable resource.</param>
    /// <param name="poolId">Identifier of the target pool.</param>
    /// <param name="key">Key used to locate the target entry.</param>
    /// <param name="modelId">Identifier of the model to use.</param>
    /// <param name="apiKey">API key used to authenticate the request.</param>
    /// <param name="endpoint">Service endpoint to call.</param>
    /// <param name="rps">Optional requests-per-second limit.</param>
    /// <param name="rpm">Optional requests-per-minute limit.</param>
    /// <param name="rpd">Optional requests-per-day limit.</param>
    /// <param name="tokensPerDay">Optional daily token limit.</param>
    /// <param name="instructions">Instructions supplied to the model or processor.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the openai addition is complete.</returns>
    public static ValueTask AddOpenAI(this IMafPool pool, string poolId, string key, string modelId, string apiKey, string? endpoint = null,
        int? rps = null, int? rpm = null, int? rpd = null, int? tokensPerDay = null, string? instructions = null,
        CancellationToken cancellationToken = default)
    {
        var options = new MafOptions
        {
            ModelId = modelId,
            Endpoint = endpoint,
            ApiKey = apiKey,
            RequestsPerSecond = rps,
            RequestsPerMinute = rpm,
            RequestsPerDay = rpd,
            TokensPerDay = tokensPerDay,
            AgentFactory = instructions is null ? static (opts, _) => CreateAgent(opts, "You are a helpful assistant.") : WithInstructions(instructions)
        };

        return pool.Add(poolId, key, options, cancellationToken);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static Func<MafOptions, CancellationToken, ValueTask<AIAgent>> WithInstructions(string instructions) =>
        (options, _) => CreateAgent(options, instructions);

    private static ValueTask<AIAgent> CreateAgent(MafOptions opts, string instructions)
    {
        OpenAIClient client = string.IsNullOrEmpty(opts.Endpoint)
            ? new OpenAIClient(new ApiKeyCredential(opts.ApiKey!))
            : new OpenAIClient(new ApiKeyCredential(opts.ApiKey!), new OpenAIClientOptions { Endpoint = new Uri(opts.Endpoint!, UriKind.Absolute) });
        var chatClient = client.GetChatClient(opts.ModelId!);
        IChatClient ichatClient = chatClient.AsIChatClient();
        AIAgent agent = ichatClient.AsAIAgent(instructions: instructions, name: opts.ModelId);
        return new ValueTask<AIAgent>(agent);
    }

    /// <summary>
    /// Unregisters an OpenAI model from the agent pool and removes the associated cache entry.
    /// </summary>
    /// <param name="pool">Pool that supplies the reusable resource.</param>
    /// <param name="poolId">Identifier of the target pool.</param>
    /// <param name="key">Key used to locate the target entry.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>True if the entry existed and was removed; false if it was not present.</returns>
    public static ValueTask<bool> RemoveOpenAI(this IMafPool pool, string poolId, string key, CancellationToken cancellationToken = default)
    {
        return pool.Remove(poolId, key, cancellationToken);
    }
}
