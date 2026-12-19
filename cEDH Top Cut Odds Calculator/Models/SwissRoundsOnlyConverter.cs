using System.Text.Json;
using System.Text.Json.Serialization;

namespace cEDH_Top_Cut_Odds_Calculator.Models
{
    public sealed class SwissRoundsOnlyConverter : JsonConverter<List<RoundModel>>
    {
        public override List<RoundModel>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;

            List<JsonElement>? rawRounds = JsonSerializer.Deserialize<List<JsonElement>>(ref reader, options);
            if (rawRounds is null)
                return null;

            var result = new List<RoundModel>();

            foreach (JsonElement roundElem in rawRounds)
            {
                if (roundElem.ValueKind != JsonValueKind.Object ||
                    !roundElem.TryGetProperty("round", out JsonElement roundProp) ||
                    roundProp.ValueKind != JsonValueKind.Number ||
                    !roundProp.TryGetInt32(out int roundNumber))
                {
                    // Stop as soon as we hit a non-numeric round (e.g., "Top 8", "Finals").
                    break;
                }

                List<Match>? matches = null;
                if (roundElem.TryGetProperty("tables", out JsonElement tablesProp) &&
                    tablesProp.ValueKind == JsonValueKind.Array)
                {
                    matches = tablesProp.Deserialize<List<Match>>(options);
                }

                result.Add(new RoundModel
                {
                    Round = roundNumber,
                    Tables = matches
                });
            }

            return result;
        }

        public override void Write(Utf8JsonWriter writer, List<RoundModel>? value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            writer.WriteStartArray();

            foreach (RoundModel round in value)
            {
                writer.WriteStartObject();
                writer.WriteNumber("round", round.Round);

                writer.WritePropertyName("tables");
                JsonSerializer.Serialize(writer, round.Tables, options);

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }
    }
}