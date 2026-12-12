using cEDH_Top_Cut_Odds_Calculator.Models;
using System;
using System.Text.Json.Serialization;

public class Tournament
{
    [JsonConverter(typeof(SwissRoundsOnlyConverter))]
    public List<RoundModel> Rounds { get; set; } = [];
	[JsonPropertyName("standings")]
	public List<Player> Players { get; set; } = [];
	public int ExpectedRounds { get; set; } = 0;

	public string GetPlayerID(string name)
	{
		return Players.First(p => p.Name == name).Id;
	}
}
