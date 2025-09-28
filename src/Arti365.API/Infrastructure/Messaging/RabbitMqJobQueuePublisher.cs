using Arti365.API.Application.Common.Interfaces.Messaging;
using Arti365.API.Domain.Entities;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace Arti365.API.Infrastructure.Messaging;

public class RabbitMqJobQueuePublisher(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqJobQueuePublisher> logger) : IJobQueuePublisher
{
    private readonly RabbitMqOptions _options = options.Value;
    private readonly RabbitMqBindingOptions _binding = options.Value.GetBinding(RabbitMqOptions.JobsBindingName);
    private readonly ILogger<RabbitMqJobQueuePublisher> _logger = logger;

    public async Task PublishJobCreatedAsync(Job job, CancellationToken cancellationToken)
    {
        try
        {
            var factory = CreateConnectionFactory();

            await using var connection = await factory.CreateConnectionAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await channel.ExchangeDeclareAsync(_binding.ExchangeName, ExchangeType.Direct, durable: _options.Durable);
            await channel.QueueDeclareAsync(_binding.QueueName, durable: _options.Durable, exclusive: false, autoDelete: false);
            await channel.QueueBindAsync(_binding.QueueName, _binding.ExchangeName, _binding.RoutingKey);

            var payload = JsonSerializer.Serialize(new
            {
                jobId = job.Id,
                job.Title,
                job.Status,
                job.CreatedAt
            });

            var body = Encoding.UTF8.GetBytes(payload);

            var properties = new BasicProperties
            {
                Persistent = _options.Durable
            };

            await channel.BasicPublishAsync(
                exchange: _binding.ExchangeName,
                routingKey: _binding.RoutingKey,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Publish sırasında hata oluştu | {JobId}", job.Id);
            throw;
        }
    }

    private ConnectionFactory CreateConnectionFactory()
    {
        return new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            VirtualHost = _options.VirtualHost,
            UserName = _options.UserName,
            Password = _options.Password
        };
    }
}
