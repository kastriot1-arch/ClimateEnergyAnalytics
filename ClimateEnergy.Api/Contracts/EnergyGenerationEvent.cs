using System.Text.Json.Serialization;

namespace ClimateEnergy.Api.Contracts;

public class EnergyGenerationEvent
{
    [JsonPropertyName("station_code")]
    public string StationCode { get; set; } = string.Empty;

    [JsonPropertyName("recorded_at")]
    public DateTimeOffset RecordedAt { get; set; }

    [JsonPropertyName("solar_output_mw")]
    public decimal SolarOutputMw { get; set; }

    [JsonPropertyName("wind_output_mw")]
    public decimal WindOutputMw { get; set; }

    [JsonPropertyName("data_quality_flag")]
    public string? DataQualityFlag { get; set; }

    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("ingested_at")]
    public DateTimeOffset IngestedAt { get; set; }
}