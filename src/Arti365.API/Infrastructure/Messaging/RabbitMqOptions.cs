namespace Arti365.API.Infrastructure.Messaging;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";
    public const string JobsBindingName = "Jobs";

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string VirtualHost { get; set; } = "/";

    public string UserName { get; set; } = "guest";

    public string Password { get; set; } = "guest";

    public bool Durable { get; set; } = true;

    public ushort PrefetchCount { get; set; } = 1;

    public Dictionary<string, RabbitMqBindingOptions> Bindings { get; set; } = new();

    public RabbitMqBindingOptions GetBinding(string bindingName)
    {
        if (Bindings.TryGetValue(bindingName, out var binding))
        {
            return binding;
        }

        throw new InvalidOperationException($"RabbitMQ ayarlarında '{bindingName}' alanı bulunamadı.");
    }
}

public sealed class RabbitMqBindingOptions
{
    public string ExchangeName { get; set; } = string.Empty;

    public string QueueName { get; set; } = string.Empty;

    public string RoutingKey { get; set; } = string.Empty;
}
