using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

TopdeckService.Configure(config);

string url = Prompt("Tournament URL or TID: ");
string username = Prompt("Player Name: ");
int expectedRounds = PromptInt("Expected Swiss Rounds (e.g. 5): ", 5);
int numberInTopCut = PromptInt("Top Cut Size (e.g. 16): ", 16);
int n = PromptInt("Number of Simulations (default 10000): ", 10000);

while (true)
{
    Console.WriteLine("\nRunning simulations...");

    try
    {
        var result = await TopCutCalculator.RunSimulations(
            url,
            username,
            expectedRounds,
            numberInTopCut,
            n);

        Console.WriteLine("\n--- Top Cut Odds ---");
        Console.WriteLine($"Current: {result.OverallOdds:P2} (Avg Rank: {result.AverageRank:F2})");
        Console.WriteLine($"Win:     {result.OddsWithWin:P2} (Avg Rank: {result.AverageRankWithWin:F2})");
        Console.WriteLine($"Draw:    {result.OddsWithDraw:P2} (Avg Rank: {result.AverageRankWithDraw:F2})");
        Console.WriteLine($"Loss:    {result.OddsWithLoss:P2} (Avg Rank: {result.AverageRankWithLoss:F2})");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\nError: {ex.Message}");
    }

    Console.Write("\nPress Enter to re-run after the next round (or type 'q' to quit): ");
    if (Console.ReadLine()?.Trim().Equals("q", StringComparison.OrdinalIgnoreCase) == true)
        break;
}

static string Prompt(string label)
{
    while (true)
    {
        Console.Write(label);
        string? input = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(input))
            return input;
    }
}

static int PromptInt(string label, int defaultValue)
{
    Console.Write(label);
    string? input = Console.ReadLine()?.Trim();
    return int.TryParse(input, out int value) && value > 0 ? value : defaultValue;
}