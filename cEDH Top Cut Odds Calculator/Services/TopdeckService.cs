using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

public static class TopdeckService
{
    public const string DefaultWorkerBaseUrl = "https://topdeck-proxy.topdeck-papajohns.workers.dev/";
    public const string DirectApiBaseUrl = "https://topdeck.gg/api/";

    private static readonly HttpClient SharedClient = new();
    private static IConfiguration? _configuration;

    private const int MaxRequestsPerWindow = 45;
    private static readonly TimeSpan WindowDuration = TimeSpan.FromSeconds(60);

    private static readonly SemaphoreSlim RateLimitLock = new(1, 1);
    private static readonly Queue<DateTimeOffset> RequestTimestamps = new();

    // Call once in Console Program.cs (with AddUserSecrets<Program>()); leave uncalled in Blazor WASM
    public static void Configure(IConfiguration configuration) => _configuration = configuration;

    public static async Task<Tournament> GetTournament(
        string TID,
        bool staffView = false,
        CancellationToken cancellationToken = default)
    {
        await WaitForRateLimitSlotAsync(cancellationToken);

        string? localApiKey = ResolveLocalApiKey();
        bool useDirectApi = !OperatingSystem.IsBrowser() && !string.IsNullOrWhiteSpace(localApiKey);

        string baseAddress = useDirectApi ? DirectApiBaseUrl : DefaultWorkerBaseUrl;
        string escapedTid = Uri.EscapeDataString(TID.Trim());
        string query = staffView ? "?view=staff" : string.Empty;

        string relativePath = useDirectApi
            ? $"v2/tournaments/{escapedTid}{query}"
            : $"tournaments/{escapedTid}{query}";

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(baseAddress), relativePath));

        if (useDirectApi)
        {
            request.Headers.TryAddWithoutValidation("Authorization", localApiKey!.Trim());
        }

        using var response = await SharedClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var tournament = await response.Content.ReadFromJsonAsync<Tournament>(cancellationToken: cancellationToken);
        if (tournament == null)
            throw new Exception("Failed to parse tournament data.");

        HandleDroppedPlayers(tournament);
        return tournament;
    }

    private static string? ResolveLocalApiKey()
    {
        if (OperatingSystem.IsBrowser())
            return null;

        string? fromConfig = _configuration?["TopDeck:ApiKey"];
        if (!string.IsNullOrWhiteSpace(fromConfig))
            return fromConfig;

        return Environment.GetEnvironmentVariable("TOPDECK_API_KEY");
    }

    private static void HandleDroppedPlayers(Tournament tournament)
    {
        if (tournament.Rounds.Count == 1)
            return;

        HashSet<string> playerIds = [.. tournament.Rounds.Last().Tables.SelectMany(t => t.Players.Select(p => p.Id)).Distinct()];
        tournament.Players.RemoveAll(p => !playerIds.Contains(p.Id));
    }

    private static async Task WaitForRateLimitSlotAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            TimeSpan delay = TimeSpan.Zero;

            await RateLimitLock.WaitAsync(cancellationToken);
            try
            {
                DateTimeOffset now = DateTimeOffset.UtcNow;
                DateTimeOffset cutoff = now - WindowDuration;

                while (RequestTimestamps.Count > 0 && RequestTimestamps.Peek() <= cutoff)
                    RequestTimestamps.Dequeue();

                if (RequestTimestamps.Count < MaxRequestsPerWindow)
                {
                    RequestTimestamps.Enqueue(now);
                    return;
                }

                DateTimeOffset oldest = RequestTimestamps.Peek();
                delay = (oldest + WindowDuration) - now + TimeSpan.FromMilliseconds(50);
                if (delay < TimeSpan.Zero)
                    delay = TimeSpan.FromMilliseconds(50);
            }
            finally
            {
                RateLimitLock.Release();
            }

            await Task.Delay(delay, cancellationToken);
        }
    }
}