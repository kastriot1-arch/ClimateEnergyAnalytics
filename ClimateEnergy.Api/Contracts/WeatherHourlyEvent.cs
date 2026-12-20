using System.Text.Json.Serialization;

namespace ClimateEnergy.Api.Contracts;

public record WeatherHourlyEvent(
    [property: JsonPropertyName("station_code")] string StationCode,
    [property: JsonPropertyName("recorded_at")] DateTimeOffset RecordedAt,
    [property: JsonPropertyName("temperature_2m_c")] decimal? Temperature2mC,
    [property: JsonPropertyName("relative_humidity_pct")] decimal? RelativeHumidityPct,
    [property: JsonPropertyName("wind_speed_10m_ms")] decimal? WindSpeed10mMs,
    [property: JsonPropertyName("wind_speed_100m_ms")] decimal? WindSpeed100mMs,
    [property: JsonPropertyName("wind_direction_deg")] decimal? WindDirectionDeg,
    [property: JsonPropertyName("shortwave_radiation_wm2")] decimal? ShortwaveRadiationWm2,
    [property: JsonPropertyName("direct_radiation_wm2")] decimal? DirectRadiationWm2,
    [property: JsonPropertyName("cloud_cover_pct")] decimal? CloudCoverPct,
    [property: JsonPropertyName("precipitation_mm")] decimal? PrecipitationMm,
    [property: JsonPropertyName("is_interpolated")] bool IsInterpolated,
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("ingested_at")] DateTimeOffset IngestedAt
);