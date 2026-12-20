using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using ClimateEnergy.Api.Configuration;
using ClimateEnergy.Api.Contracts;
using ClimateEnergy.Api.Data;
using ClimateEnergy.Api.Services.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClimateEnergy.Api.Services.Ingestion;

public class EnergyIngestionService
{
    private const string BaseUrl = "https://api.energy-charts.info/public_power";

    private readonly HttpClient _httpClient;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IKafkaProducerService _kafkaProducer;
    private readonly KafkaSettings _kafkaSettings;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<EnergyIngestionService> _logger;

    public EnergyIngestionService(
        HttpClient httpClient,
        IServiceScopeFactory scopeFactory,
        IKafkaProducerService kafkaProducer,
        IOptions<KafkaSettings> kafkaOptions,
        IWebHostEnvironment environment,
        ILogger<EnergyIngestionService> logger)
    {
        _httpClient = httpClient;
        _scopeFactory = scopeFactory;
        _kafkaProducer = kafkaProducer;
        _kafkaSettings = kafkaOptions.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task<IngestionSummary> SyncActiveStationsAsync(
        string countryCode = "de",
        int pastDays = 1,
        int forecastDays = 1,
        bool saveCsvSnapshot = true,
        CancellationToken cancellationToken = default)
    {
        var stationsProcessed = 0;
        var eventsPublished = 0;
        var errors = new List<string>();

        var stations = await GetActiveStationsAsync(cancellationToken);
        if (stations.Count == 0)
        {
            errors.Add("No active stations found in database.");
            return new IngestionSummary(stationsProcessed, eventsPublished, errors);
        }

        var normalizedCountry = countryCode.Trim().ToLowerInvariant();
        var startDate = DateTimeOffset.UtcNow.Date.AddDays(-pastDays);
        var endDate = DateTimeOffset.UtcNow.Date.AddDays(forecastDays);

        var url = $"{BaseUrl}?country={Uri.EscapeDataString(normalizedCountry)}" +
                  $"&start={startDate:yyyy-MM-dd}&end={endDate:yyyy-MM-dd}";

        using var response = await SendWithRateLimitRetryAsync(url, cancellationToken);
        if (response is null || !response.IsSuccessStatusCode)
        {
            errors.Add(
                $"Energy-Charts request failed ({(int?)response?.StatusCode ?? 0}) for '{normalizedCountry}'.");
            return new IngestionSummary(stationsProcessed, eventsPublished, errors);
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var hourlyEvents = ParseEnergyChartsResponse(json);

        var snapshotRows = new List<EnergyGenerationEvent>();
        var ingestedAt = DateTimeOffset.UtcNow;

        foreach (var station in stations)
        {
            var stationEvents = new List<EnergyGenerationEvent>(hourlyEvents.Count);

            foreach (var point in hourlyEvents)
            {
                var evt = new EnergyGenerationEvent
                {
                    StationCode = station.StationCode,
                    RecordedAt = point.RecordedAt,
                    SolarOutputMw = Math.Max(0m, Math.Round(point.SolarMw, 2)),
                    WindOutputMw = Math.Max(0m, Math.Round(point.WindMw, 2)),
                    DataQualityFlag = point.HasMissingSeries ? "partial_series" : "ok",
                    Source = $"energy-charts:{normalizedCountry}",
                    IngestedAt = ingestedAt
                };

                await _kafkaProducer.ProduceAsync(
                    _kafkaSettings.EnergyTopic,
                    station.StationCode,
                    evt,
                    cancellationToken);

                stationEvents.Add(evt);
                eventsPublished++;
            }

            stationsProcessed++;
            snapshotRows.AddRange(stationEvents);
        }

        if (saveCsvSnapshot && snapshotRows.Count > 0)
        {
            var csvPath = await WriteCsvSnapshotAsync(normalizedCountry, snapshotRows, cancellationToken);
            _logger.LogInformation("Wrote energy CSV snapshot to {CsvPath}", csvPath);
        }

        return new IngestionSummary(stationsProcessed, eventsPublished, errors);
    }

    private async Task<List<ActiveStationRow>> GetActiveStationsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Stations
            .AsNoTracking()
            .Where(s => s.status.ToLower() == "active")
            .Select(s => new ActiveStationRow(s.station_id, s.station_code))
            .ToListAsync(cancellationToken);
    }

    private async Task<HttpResponseMessage?> SendWithRateLimitRetryAsync(
        string url,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var response = await _httpClient.GetAsync(url, cancellationToken);
            if (response.StatusCode != HttpStatusCode.TooManyRequests)
            {
                return response;
            }

            var retryAfter = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(15);
            _logger.LogWarning(
                "Energy-Charts rate-limited request (429). Waiting {DelaySeconds}s before retry.",
                retryAfter.TotalSeconds);

            response.Dispose();
            await Task.Delay(retryAfter, cancellationToken);
        }

        return await _httpClient.GetAsync(url, cancellationToken);
    }

    private static List<HourlyEnergyBucket> ParseEnergyChartsResponse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("unix_seconds", out var unixArray) ||
            !root.TryGetProperty("production_types", out var seriesArray))
        {
            return [];
        }

        var timestamps = new List<DateTimeOffset>();
        foreach (var ts in unixArray.EnumerateArray())
        {
            if (ts.TryGetInt64(out var seconds))
            {
                timestamps.Add(DateTimeOffset.FromUnixTimeSeconds(seconds));
            }
        }

        var solarSeries = FindSeries(seriesArray, "Solar");
        var windOnshoreSeries = FindSeries(seriesArray, "Wind onshore");
        var windOffshoreSeries = FindSeries(seriesArray, "Wind offshore");

        var hasMissing = solarSeries is null || (windOnshoreSeries is null && windOffshoreSeries is null);

        var grouped = new Dictionary<DateTimeOffset, (List<decimal> Solar, List<decimal> Wind)>();

        for (var i = 0; i < timestamps.Count; i++)
        {
            var hourUtc = new DateTimeOffset(
                timestamps[i].UtcDateTime.Year,
                timestamps[i].UtcDateTime.Month,
                timestamps[i].UtcDateTime.Day,
                timestamps[i].UtcDateTime.Hour,
                0,
                0,
                TimeSpan.Zero);

            if (!grouped.TryGetValue(hourUtc, out var bucket))
            {
                bucket = ([], []);
                grouped[hourUtc] = bucket;
            }

            if (TryGetDecimal(solarSeries, i, out var solarMw))
            {
                bucket.Solar.Add(solarMw);
            }

            decimal windMw = 0m;
            var hasWind = false;
            if (TryGetDecimal(windOnshoreSeries, i, out var onshore))
            {
                windMw += onshore;
                hasWind = true;
            }
            if (TryGetDecimal(windOffshoreSeries, i, out var offshore))
            {
                windMw += offshore;
                hasWind = true;
            }

            if (hasWind)
            {
                bucket.Wind.Add(windMw);
            }
        }

        return grouped
            .OrderBy(kvp => kvp.Key)
            .Select(kvp => new HourlyEnergyBucket(
                kvp.Key,
                kvp.Value.Solar.Count > 0 ? kvp.Value.Solar.Average() : 0m,
                kvp.Value.Wind.Count > 0 ? kvp.Value.Wind.Average() : 0m,
                hasMissing || kvp.Value.Solar.Count == 0 || kvp.Value.Wind.Count == 0))
            .ToList();
    }

    private static JsonElement? FindSeries(JsonElement seriesArray, string targetName)
    {
        foreach (var item in seriesArray.EnumerateArray())
        {
            if (item.TryGetProperty("name", out var nameProp) &&
                string.Equals(nameProp.GetString(), targetName, StringComparison.OrdinalIgnoreCase) &&
                item.TryGetProperty("data", out var dataProp) &&
                dataProp.ValueKind == JsonValueKind.Array)
            {
                return dataProp;
            }
        }

        return null;
    }

    private static bool TryGetDecimal(JsonElement? series, int index, out decimal value)
    {
        value = 0m;
        if (series is null)
        {
            return false;
        }

        var array = series.Value;
        if (index >= array.GetArrayLength())
        {
            return false;
        }

        var element = array[index];
        if (element.ValueKind == JsonValueKind.Null)
        {
            return false;
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out value))
        {
            return true;
        }

        return false;
    }

    private async Task<string> WriteCsvSnapshotAsync(
        string countryCode,
        List<EnergyGenerationEvent> rows,
        CancellationToken cancellationToken)
    {
        var exportDir = Path.Combine(_environment.ContentRootPath, "exports");
        Directory.CreateDirectory(exportDir);

        var fileName = $"energy_snapshot_{countryCode}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
        var fullPath = Path.Combine(exportDir, fileName);

        var sb = new StringBuilder();
        sb.AppendLine("station_code,recorded_at,solar_output_mw,wind_output_mw,data_quality_flag,source,ingested_at");

        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(row.StationCode),
                EscapeCsv(row.RecordedAt.ToString("O", CultureInfo.InvariantCulture)),
                row.SolarOutputMw.ToString("0.00", CultureInfo.InvariantCulture),
                row.WindOutputMw.ToString("0.00", CultureInfo.InvariantCulture),
                EscapeCsv(row.DataQualityFlag ?? string.Empty),
                EscapeCsv(row.Source),
                EscapeCsv(row.IngestedAt.ToString("O", CultureInfo.InvariantCulture))));
        }

        await File.WriteAllTextAsync(fullPath, sb.ToString(), Encoding.UTF8, cancellationToken);
        return fullPath;
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }

    private sealed record ActiveStationRow(int StationId, string StationCode);
    private sealed record HourlyEnergyBucket(
        DateTimeOffset RecordedAt,
        decimal SolarMw,
        decimal WindMw,
        bool HasMissingSeries);
}