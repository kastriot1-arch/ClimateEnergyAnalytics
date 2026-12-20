using System.Text.Json;
using ClimateEnergy.Api.Configuration;
using ClimateEnergy.Api.Contracts;
using ClimateEnergy.Api.Data;
using ClimateEnergy.Api.Entities;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ClimateEnergy.Api.Services.Kafka;

public class WeatherHourlyConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KafkaSettings _kafkaSettings;
    private readonly ILogger<WeatherHourlyConsumerService> _logger;

    public WeatherHourlyConsumerService(
        IServiceScopeFactory scopeFactory,
        IOptions<KafkaSettings> kafkaOptions,
        ILogger<WeatherHourlyConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _kafkaSettings = kafkaOptions.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        var config = new ConsumerConfig
        {
            BootstrapServers = _kafkaSettings.BootstrapServers,
            GroupId = "climate-energy-weather-consumer",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(_kafkaSettings.WeatherTopic);

        _logger.LogInformation(
            "Subscribed to Kafka topic '{Topic}' with group '{GroupId}'",
            _kafkaSettings.WeatherTopic,
            config.GroupId);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result = null;

                try
                {
                    result = consumer.Consume(stoppingToken);
                    if (result?.Message?.Value is null)
                    {
                        continue;
                    }

                    var evt = JsonSerializer.Deserialize<WeatherHourlyEvent>(result.Message.Value);
                    if (evt is null)
                    {
                        _logger.LogWarning(
                            "Skipped null WeatherHourlyEvent at offset {Offset}",
                            result.Offset.Value);
                        consumer.Commit(result);
                        continue;
                    }

                    await PersistWeatherEventAsync(evt, stoppingToken);
                    consumer.Commit(result);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Kafka consume error: {Reason}", ex.Error.Reason);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to persist weather message at partition {Partition} offset {Offset}",
                        result?.Partition.Value,
                        result?.Offset.Value);

                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task PersistWeatherEventAsync(WeatherHourlyEvent evt, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var station = await dbContext.Stations
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.station_code == evt.StationCode, cancellationToken);

        if (station is null)
        {
            _logger.LogWarning(
                "Station '{StationCode}' not found in Stations table; skipping event at {RecordedAt}",
                evt.StationCode,
                evt.RecordedAt);
            return;
        }

        var recordedAtUtc = evt.RecordedAt.ToUniversalTime();
        var ingestedAtUtc = evt.IngestedAt.ToUniversalTime();

        var existing = await dbContext.Hourly_Weather
            .FirstOrDefaultAsync(
                hw => hw.station_id == station.station_id && hw.recorded_at == recordedAtUtc,
                cancellationToken);

        if (existing is null)
        {
            var entity = new Hourly_Weather
            {
                station_id = station.station_id,
                recorded_at = recordedAtUtc,
                temperature_2m_c = evt.Temperature2mC ?? 0m,
                relative_humidity_pct = evt.RelativeHumidityPct ?? 0m,
                wind_speed_10m_ms = evt.WindSpeed10mMs ?? 0m,
                wind_speed_100m_ms = evt.WindSpeed100mMs ?? 0m,
                wind_direction_deg = evt.WindDirectionDeg ?? 0m,
                shortwave_radiation_wm2 = evt.ShortwaveRadiationWm2 ?? 0m,
                direct_radiation_wm2 = evt.DirectRadiationWm2 ?? 0m,
                cloud_cover_pct = evt.CloudCoverPct ?? 0m,
                precipitation_mm = evt.PrecipitationMm ?? 0m,
                is_interpolated = evt.IsInterpolated,
                ingested_at = ingestedAtUtc
            };

            dbContext.Hourly_Weather.Add(entity);
        }
        else
        {
            existing.temperature_2m_c = evt.Temperature2mC ?? 0m;
            existing.relative_humidity_pct = evt.RelativeHumidityPct ?? 0m;
            existing.wind_speed_10m_ms = evt.WindSpeed10mMs ?? 0m;
            existing.wind_speed_100m_ms = evt.WindSpeed100mMs ?? 0m;
            existing.wind_direction_deg = evt.WindDirectionDeg ?? 0m;
            existing.shortwave_radiation_wm2 = evt.ShortwaveRadiationWm2 ?? 0m;
            existing.direct_radiation_wm2 = evt.DirectRadiationWm2 ?? 0m;
            existing.cloud_cover_pct = evt.CloudCoverPct ?? 0m;
            existing.precipitation_mm = evt.PrecipitationMm ?? 0m;
            existing.is_interpolated = evt.IsInterpolated;
            existing.ingested_at = ingestedAtUtc;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}