namespace ClimateEnergy.Api.Services.Kafka
{
    public interface IKafkaProducerService
    {
        Task ProduceAsync<T>(string topic, string key, T payload, CancellationToken cancellationToken = default);
    }
}
