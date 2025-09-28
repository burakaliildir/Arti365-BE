using Arti365.API.Application.Common.Interfaces.Notifications;
using Arti365.API.Domain.Enums;
using Arti365.API.Domain.Repositories;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace Arti365.API.Infrastructure.Messaging;

public sealed class JobQueueBackgroundService(
    IJobRepository jobRepository,
    IOptions<RabbitMqOptions> options,
    IJobStatusNotifier jobStatusNotifier,
    ILogger<JobQueueBackgroundService> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IJobRepository _jobRepository = jobRepository;
    private readonly RabbitMqOptions _options = options.Value;
    private readonly RabbitMqBindingOptions _binding = options.Value.GetBinding(RabbitMqOptions.JobsBindingName);
    private readonly ILogger<JobQueueBackgroundService> _logger = logger;
    private readonly IJobStatusNotifier _jobStatusNotifier = jobStatusNotifier;

    private IConnection? _connection;
    private IChannel? _channel;
    private CancellationToken _stoppingToken;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var factory = CreateConnectionFactory();

            _connection = await factory.CreateConnectionAsync(stoppingToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

            await _channel.ExchangeDeclareAsync(_binding.ExchangeName, ExchangeType.Direct, durable: _options.Durable);
            await _channel.QueueDeclareAsync(_binding.QueueName, durable: _options.Durable, exclusive: false, autoDelete: false, arguments: null);
            await _channel.QueueBindAsync(_binding.QueueName, _binding.ExchangeName, _binding.RoutingKey, arguments: null);

            var prefetchCount = _options.PrefetchCount == 0 ? (ushort)1 : _options.PrefetchCount;
            if (_options.PrefetchCount == 0)
            {
                _logger.LogWarning("Prefetch değeri 0 olamaz. Varsayılan olarak 1 kullanılacak.");
            }

            await _channel.BasicQosAsync(0, prefetchCount: prefetchCount, global: false);

            _stoppingToken = stoppingToken;

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += OnMessageReceivedAsync;

            await _channel.BasicConsumeAsync(queue: _binding.QueueName, autoAck: false, consumer: consumer);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Consume edilirken hata oluştu.");
        }
    }

    private async Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs eventArgs)
    {
        if (_channel is null)
        {
            return;
        }

        try
        {
            var payload = Encoding.UTF8.GetString(eventArgs.Body.Span);
            var message = JsonSerializer.Deserialize<JobQueueMessage>(payload, SerializerOptions);

            if (message is null || message.JobId == Guid.Empty)
            {
                _logger.LogWarning("Geçersiz iş kaydı tespit edildi. | {Payload}", payload);
                await _channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
                return;
            }

            var job = await _jobRepository.GetByIdAsync(message.JobId, _stoppingToken);
            if (job is null)
            {
                _logger.LogWarning("Böyle bir iş kaydı bulunamadı. | {JobId}", message.JobId);
                await _channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(2), _stoppingToken);

            job.Status = JobStatus.Processing;
            await _jobRepository.UpdateAsync(job, _stoppingToken);
            await _jobStatusNotifier.NotifyStatusChangedAsync(job, _stoppingToken);

            await Task.Delay(TimeSpan.FromSeconds(2), _stoppingToken);

            // Hem başarılı çıktıyı hem başarısız çıktıyı simüle etmek için random kullanıldı.
            var succeeded = Random.Shared.Next(0, 2) == 0;
            job.Status = succeeded ? JobStatus.Done : JobStatus.Failed;
            await _jobRepository.UpdateAsync(job, _stoppingToken);
            await _jobStatusNotifier.NotifyStatusChangedAsync(job, _stoppingToken);

            await _channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
        }
        catch (Exception)
        {
            await _channel!.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync();
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync();
        }

        await base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _channel?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _connection?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        base.Dispose();
    }

    private ConnectionFactory CreateConnectionFactory()
    {
        return new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            VirtualHost = _options.VirtualHost,
            UserName = _options.UserName,
            Password = _options.Password,
        };
    }

    private sealed record JobQueueMessage(Guid JobId, string Title, JobStatus Status, DateTime CreatedAt);
}
