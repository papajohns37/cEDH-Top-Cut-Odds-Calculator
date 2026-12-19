using System;
using System.Reflection;
using System.Text.Json;

public static class TournamentSimulator
{
	static double drawRate = 0.3098;
	static int winPoints = 5;
	static int drawPoints = 1;

	public static T DeepCopy<T>(T obj)
	{
		var json = JsonSerializer.Serialize(obj);
		return JsonSerializer.Deserialize<T>(json);
	}

	public static int SimulateTournament(Tournament tournament, string playerId, MatchResult nextPlayerResult = MatchResult.Unknown)
	{
		Tournament simulatedTournament = DeepCopy<Tournament>(tournament);
		if (simulatedTournament.Rounds.Count != 0 && simulatedTournament.Rounds.Last().Tables.Any(t => t.Status != "Completed"))
		{
			simulatedTournament.Rounds.RemoveAt(simulatedTournament.Rounds.Count - 1);
		}

		int startingCount = simulatedTournament.Rounds.Count;
		while (simulatedTournament.Rounds.Count != simulatedTournament.ExpectedRounds)
		{
			RoundModel round = new();
			round.Round = simulatedTournament.Rounds.Count + 1;
			List<Player> shuffledPlayers = [.. simulatedTournament.Players.Shuffle()];
			//TODO: Refactor this based on the following pattern:
			//1. Pair players into matches using an interface which can either be random or an attempt to copy topdeck
			//2. Determine the match results randomly
			while (shuffledPlayers.Count() >= 4)
			{
				Player[] players = [.. shuffledPlayers.GetRange(0, 4)];
				shuffledPlayers.RemoveRange(0, 4);
				string? winner = null;
				string? winnerId = null;

				bool isDraw = Random.Shared.NextDouble() < drawRate;
				if (startingCount == simulatedTournament.Rounds.Count && nextPlayerResult != MatchResult.Unknown && players.Any(p => p.Id == playerId))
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

				round.Tables.Add(match);
			}

			if (shuffledPlayers.Count > 0)
			{

                Match match = new()
                {
                    Players = [.. shuffledPlayers],
                    Status = "Completed",
                    Table = "Byes"
                };
                round.Tables.Add(match);
            }

            simulatedTournament.Rounds.Add(round);
		}

		//Determine standings
		//TODO: Byes are likely not being managed correctly right now, it looks like all byes are one table that does not have a winner in the api
		Dictionary<string, PlayerResults> standings = simulatedTournament.Players.ToDictionary(p => p.Id, p => new PlayerResults(0, new List<string>(), 0, 0.0));
		foreach (RoundModel round in simulatedTournament.Rounds)
		{
			foreach (Match match in round.Tables)
			{
				foreach (Player p in match.Players)
				{
					standings[p.Id].opponentIds.AddRange(match.Players.Where(op => op.Id != p.Id).Select(op => op.Id));
                    if (match.WinnerId == p.Id || match.Table == "Byes")
					{
						standings[p.Id].points += winPoints;
						standings[p.Id].wins += 1;
                    }
					else if (match.WinnerId == "Draw")
					{
                        standings[p.Id].points += drawPoints;
                    }
				}
			}
		}
		//Update OPW
		foreach (string pId in standings.Keys)
		{
			//TODO: Instead of expected rounds, need to account for byes
			//TODO: Audit opw since something seems like it is still wrong here
			standings[pId].opw = standings[pId].opponentIds
				.Sum(opId => (double)standings[opId].wins / simulatedTournament.ExpectedRounds) / (double)standings[pId].opponentIds.Count;
        }
		simulatedTournament.Players = simulatedTournament.Players.OrderByDescending(p => standings[p.Id].points).ThenByDescending(p => standings[p.Id].opw).ToList();
		return simulatedTournament.Players.FindIndex(p => p.Id == playerId) + 1;
    }

	class PlayerResults(int points, List<string> opponentIds, int wins, double opw){
		public int points { get; set; } = points;
		public List<string> opponentIds { get; set; } = opponentIds;
		public int wins { get; set; } = wins;
		public double opw { get; set; } = opw;
	}

	public enum MatchResult
	{
		Win,
		Draw,
		Loss,
		Unknown
	}
}
