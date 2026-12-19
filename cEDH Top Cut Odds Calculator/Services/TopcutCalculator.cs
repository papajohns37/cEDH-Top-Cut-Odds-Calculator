using System;

public static class TopCutCalculator
{
	public static async Task<TopCutSimulationResult> RunSimulations(string url, string username, string apiKey, int expectedRounds, int numberInTopCut, int n)
	{
		string TID = GetTID(url);
		Tournament tournament = await TopdeckService.GetTournament(TID, apiKey);
		tournament.ExpectedRounds = expectedRounds;
		string playerId = tournament.GetPlayerID(username);

        double totalRank;
        int topCutCount;

		// Find overall
		totalRank = 0;
		topCutCount = 0;
        for (int i = 0; i < n; i++)
		{
			int rank = TournamentSimulator.SimulateTournament(tournament, playerId);
			totalRank += rank;
			if (rank <= numberInTopCut)
			{
				topCutCount++;
			}
		}
		double overallOdds = (double)topCutCount / n;
		double averageRank = totalRank / n;

        // Find win
        totalRank = 0;
        topCutCount = 0;
        for (int i = 0; i < n; i++)
        {
            int rank = TournamentSimulator.SimulateTournament(tournament, playerId, TournamentSimulator.MatchResult.Win);
            totalRank += rank;
            if (rank <= numberInTopCut)
            {
                topCutCount++;
            }
        }
        double oddsWithWin = (double)topCutCount / n;
        double averageRankWithWin = totalRank / n;

        // Find draw
        totalRank = 0;
        topCutCount = 0;
        for (int i = 0; i < n; i++)
        {
            int rank = TournamentSimulator.SimulateTournament(tournament, playerId, TournamentSimulator.MatchResult.Draw);
            totalRank += rank;
            if (rank <= numberInTopCut)
            {
                topCutCount++;
            }
        }
        double oddsWithDraw = (double)topCutCount / n;
        double averageRankWithDraw = totalRank / n;

        // Find loss
        totalRank = 0;
        topCutCount = 0;
        for (int i = 0; i < n; i++)
        {
            int rank = TournamentSimulator.SimulateTournament(tournament, playerId, TournamentSimulator.MatchResult.Loss);
            totalRank += rank;
            if (rank <= numberInTopCut)
            {
                topCutCount++;
            }
        }
        double oddsWithLoss = (double)topCutCount / n;
        double averageRankWithLoss = totalRank / n;

        return new(overallOdds, averageRank, oddsWithWin, averageRankWithWin, oddsWithDraw, averageRankWithDraw, oddsWithLoss, averageRankWithLoss);
	}

	public static string GetTID(string url)
	{
        if (url.Contains("/"))
        {
            return url.Split('/').Last().Split('#')[0];
        }

        return url;
	}

	public record TopCutSimulationResult(
		double OverallOdds,
		double AverageRank,
		double OddsWithWin,
		double AverageRankWithWin,
		double OddsWithDraw,
		double AverageRankWithDraw,
		double OddsWithLoss,
		double AverageRankWithLoss);
}
