using System;
using System.Text.Json.Serialization;

public record class Match
{
    public Player[] Players { get; set; } = [];
    public string? Winner { get; set; } = null;
    [JsonPropertyName("winner_id")]
    public string? WinnerId { get; set; } = null;
    public string Status { get; set; } = "";
    [JsonPropertyName("table")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Table { get; set; }
}
