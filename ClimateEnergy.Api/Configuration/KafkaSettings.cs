namespace ClimateEnergy.Api.Configuration;

public class KafkaSettings
{
    public const string SectionName = "Kafka";

    public string BootstrapServers { get; set; } = "localhost:9092";
    public string WeatherTopic { get; set; } = "weather.hourly";
    public string EnergyTopic { get; set; } = "energy.generation";
}