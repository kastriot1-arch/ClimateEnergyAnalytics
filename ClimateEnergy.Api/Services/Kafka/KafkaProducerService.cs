using System.Text.Json;
using ClimateEnergy.Api.Configuration;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace ClimateEnergy.Api.Services.Kafka
{
    public class KafkaProducerService : IKafkaProducerService, IDisposable
    {
        private readonly IProducer<string, string> _producer; 
        private readonly ILogger<KafkaProducerService> _logger;

        public KafkaProducerService(IOptions<KafkaSettings> options, ILogger<KafkaProducerService> logger)
        {
            _logger = logger;

            var config = new ProducerConfig
            {
                BootstrapServers = options.Value.BootstrapServers,
                Acks = Acks.All,
                EnableIdempotence = true,
                MessageTimeoutMs = 10000
            };

            _producer = new ProducerBuilder<string, string>(config).Build();
        }

        public async Task ProduceAsync<T>(string topic, string key, T payload, CancellationToken cancellationToken = default)
        {
            var json = JsonSerializer.Serialize(payload);

            var message = new Message<string, string>
            {
                Key = key,
                Value = json
            };

            var result = await _producer.ProduceAsync(topic, message, cancellationToken);

            _logger.LogDebug(
                "Published key '{Key}' to {Topic} [Partition {Partition} @ Offset {Offset}]",
                key, result.Topic, result.Partition.Value, result.Offset.Value);
        }

        public void Dispose()
        {
            _producer.Flush(TimeSpan.FromSeconds(5));
            _producer.Dispose();
        }
    }
}
