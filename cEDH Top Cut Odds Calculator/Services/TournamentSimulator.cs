using System;

public static class TournamentSimulator
{
	static double drawRate = 0.3098;
	static int winPoints = 5;
	static int drawPoints = 1;

	public static int SimulateTournament(Tournament tournament, string playerId, MatchResult nextPlayerResult = MatchResult.Unknown)
	{
		if (tournament.Rounds.Count != 0 && tournament.Rounds.Last().Tables.Any(t => t.Status != "Completed"))
		{
			tournament.Rounds.RemoveAt(tournament.Rounds.Count - 1);
		}

		int startingCount = tournament.Rounds.Count;
		while (tournament.Rounds.Count != tournament.ExpectedRounds)
		{
			RoundModel round = new();
			round.Round = tournament.Rounds.Count + 1;
			List<Player> shuffledPlayers = [.. tournament.Players.Shuffle()];
			while (shuffledPlayers.Count() >= 4)
			{
				Player[] players = shuffledPlayers.GetRange(0, 4).ToArray();
				shuffledPlayers.RemoveRange(0, 4);
				string? winner = null;
				string? winnerId = null;

				bool isDraw = Random.Shared.NextDouble() < drawRate;
				if (startingCount == tournament.Rounds.Count && nextPlayerResult != MatchResult.Unknown && players.Any(p => p.Id == playerId))
				{
					if (nextPlayerResult == MatchResult.Win)
					{
						winner = players.First(p => p.Id == playerId).Name;
						winnerId = playerId;
					}
					else if (nextPlayerResult == MatchResult.Draw)
					{
                        winner = null;
                        winnerId = "Draw";
                    }
					else
					{
						Player p = players.Where(p => p.Id != playerId).First();

                        winner = p.Name;
						winnerId = p.Id;
					}
				}
				else if (isDraw)
				{
					winner = null;
					winnerId = "Draw";
				}
				else
				{
					winner = players[0].Name;
					winnerId = players[0].Id;
				}

				Match match = new()
				{
					Players = players,
					Winner = winner,
					WinnerId = winnerId,
					Status = "Completed"
				};
			}
		}

		//Determine standings
		// Player id -> results
		Dictionary<string, >
	}

	record PlayerResults(int points, List<string> opponentIds, double winRate);

	public enum MatchResult
	{
		Win,
		Draw,
		Loss,
		Unknown
	}
}
