using System.Globalization;
using System.Net.Http.Json;
using ClimateEnergy.Api.Configuration;
using ClimateEnergy.Api.Contracts;
using ClimateEnergy.Api.Data;
using ClimateEnergy.Api.Services.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClimateEnergy.Api.Services.Ingestion;

public record IngestionSummary(int StationsProcessed, int EventsPublished, List<string> Errors);

public class OpenMeteoIngestionService
{
    private readonly HttpClient _httpClient;
    private readonly AppDbContext _dbContext;
    private readonly IKafkaProducerService _kafkaProducer;
    private readonly KafkaSettings _kafkaSettings;
    private readonly ILogger<OpenMeteoIngestionService> _logger;

    public OpenMeteoIngestionService(
        HttpClient httpClient,
        AppDbContext dbContext,
        IKafkaProducerService kafkaProducer,
        IOptions<KafkaSettings> kafkaOptions,
        ILogger<OpenMeteoIngestionService> logger)
    {
        _httpClient = httpClient;
        _dbContext = dbContext;
        _kafkaProducer = kafkaProducer;
        _kafkaSettings = kafkaOptions.Value;
        _logger = logger;
    }

    public async Task<IngestionSummary> SyncActiveStationsAsync(
        int pastDays = 1,
        int forecastDays = 1,
        CancellationToken cancellationToken = default)
    {
        var stations = await _dbContext.Stations
            .AsNoTracking()
            .Where(s => s.status.ToLower() == "active")
            .ToListAsync(cancellationToken);

        var errors = new List<string>();
        var eventsPublished = 0;

        if (stations.Count == 0)
        {
            _logger.LogWarning("No active stations found in database.");
            return new IngestionSummary(0, 0, errors);
        }

        foreach (var station in stations)
        {
            try
            {
                var lat = station.latitude.ToString(CultureInfo.InvariantCulture);
                var lon = station.longitude.ToString(CultureInfo.InvariantCulture);

                var url =
                    $"https://api.open-meteo.com/v1/forecast" +
                    $"?latitude={lat}&longitude={lon}" +
                    $"&hourly=temperature_2m,relative_humidity_2m,wind_speed_10m,wind_speed_100m,wind_direction_10m,shortwave_radiation,direct_radiation,cloud_cover,precipitation" +
                    $"&wind_speed_unit=ms&timezone=UTC" +
                    $"&past_days={pastDays}&forecast_days={forecastDays}";

                var response = await _httpClient.GetFromJsonAsync<OpenMeteoResponse>(url, cancellationToken);

                if (response?.Hourly is null || response.Hourly.Time.Count == 0)
                {
                    errors.Add($"{station.station_code}: Open-Meteo returned empty hourly data.");
                    continue;
                }

                var hourly = response.Hourly;
                var ingestedAt = DateTimeOffset.UtcNow;

                for (var i = 0; i < hourly.Time.Count; i++)
                {
                    var parsedTime = DateTime.Parse(hourly.Time[i], CultureInfo.InvariantCulture);
                    var recordedAtUtc = new DateTimeOffset(DateTime.SpecifyKind(parsedTime, DateTimeKind.Utc));

                    var evt = new WeatherHourlyEvent(
                        StationCode: station.station_code,
                        RecordedAt: recordedAtUtc,
                        Temperature2mC: GetAt(hourly.Temperature2m, i),
                        RelativeHumidityPct: GetAt(hourly.RelativeHumidity2m, i),
                        WindSpeed10mMs: GetAt(hourly.WindSpeed10m, i),
                        WindSpeed100mMs: GetAt(hourly.WindSpeed100m, i),
                        WindDirectionDeg: GetAt(hourly.WindDirection10m, i),
                        ShortwaveRadiationWm2: GetAt(hourly.ShortwaveRadiation, i),
                        DirectRadiationWm2: GetAt(hourly.DirectRadiation, i),
                        CloudCoverPct: GetAt(hourly.CloudCover, i),
                        PrecipitationMm: GetAt(hourly.Precipitation, i),
                        IsInterpolated: false,
                        Source: "open-meteo",
                        IngestedAt: ingestedAt
                    );

                    await _kafkaProducer.ProduceAsync(
                        _kafkaSettings.WeatherTopic,
                        key: station.station_code,
                        payload: evt,
                        cancellationToken: cancellationToken);

                    eventsPublished++;
                }

                _logger.LogInformation(
                    "Published {Count} hourly weather events for station {StationCode}",
                    hourly.Time.Count, station.station_code);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ingest Open-Meteo data for station {StationCode}", station.station_code);
                errors.Add($"{station.station_code}: {ex.Message}");
            }
        }

        return new IngestionSummary(stations.Count, eventsPublished, errors);
    }

    private static decimal? GetAt(List<decimal?> list, int index) =>
        index < list.Count ? list[index] : null;
}