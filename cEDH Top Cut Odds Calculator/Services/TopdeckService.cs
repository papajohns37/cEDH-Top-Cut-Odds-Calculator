using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

public static class TopdeckService
{
    private static readonly string baseUrl = "https://topdeck.gg/api/";
    private static readonly HttpClient client = new()
    {
        BaseAddress = new Uri(baseUrl),
    };

    // TopDeck v2 GET limit is 50/min; keep a slight buffer (45 per 60s)
    private const int MaxRequestsPerWindow = 45;
    private static readonly TimeSpan WindowDuration = TimeSpan.FromSeconds(60);

    private static readonly SemaphoreSlim RateLimitLock = new(1, 1);
    private static readonly Queue<DateTimeOffset> RequestTimestamps = new();

    public static async Task<Tournament> GetTournament(string TID, string apiKey, CancellationToken cancellationToken = default)
    {
        await WaitForRateLimitSlotAsync(cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"v2/tournaments/{Uri.EscapeDataString(TID.Trim())}");
        request.Headers.TryAddWithoutValidation("Authorization", apiKey);

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var tournament = await response.Content.ReadFromJsonAsync<Tournament>(cancellationToken: cancellationToken);

        if (tournament == null)
            throw new Exception("Failed to parse tournament data.");

        HandleDroppedPlayers(tournament);

        return tournament;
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
                {
                    RequestTimestamps.Dequeue();
                }

                if (RequestTimestamps.Count < MaxRequestsPerWindow)
                {
                    RequestTimestamps.Enqueue(now);
                    return;
                }

                // Oldest request in window must age out before a new slot opens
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