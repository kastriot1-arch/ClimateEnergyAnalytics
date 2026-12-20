using System.Text.Json.Serialization;

namespace ClimateEnergy.Api.Services.Ingestion
{
    public class OpenMeteoResponse
    {
        [JsonPropertyName("hourly")]
        public OpenMeteoHourly? Hourly { get; set; }
    }

    public class OpenMeteoHourly
    {
        [JsonPropertyName("time")]
        public List<string> Time { get; set; } = new List<string>();

        [JsonPropertyName("temperature_2m")]
        public List<decimal?> Temperature2m { get; set; } = new List<decimal?>();

        [JsonPropertyName("relative_humidity_2m")]
        public List<decimal?> RelativeHumidity2m { get; set; } = new List<decimal?>();

        [JsonPropertyName("wind_speed_10m")]
        public List<decimal?> WindSpeed10m { get; set; } = new List<decimal?>();

        [JsonPropertyName("wind_speed_100m")]
        public List<decimal?> WindSpeed100m { get; set; } = new List<decimal?>();

        [JsonPropertyName("wind_direction_10m")]
        public List<decimal?> WindDirection10m { get; set; } = new List<decimal?>();

        [JsonPropertyName("shortwave_radiation")]
        public List<decimal?> ShortwaveRadiation { get; set; } = new List<decimal?>();

        [JsonPropertyName("direct_radiation")]
        public List<decimal?> DirectRadiation { get; set; } = new List<decimal?>();

        [JsonPropertyName("cloud_cover")]
        public List<decimal?> CloudCover { get; set; } = new List<decimal?>();

        [JsonPropertyName("precipitation")]
        public List<decimal?> Precipitation { get; set; } = new List<decimal?>();
    }
}