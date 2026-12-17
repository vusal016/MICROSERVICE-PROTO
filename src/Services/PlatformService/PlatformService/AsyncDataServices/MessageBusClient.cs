using PlatformService.Dtos;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace PlatformService.AsyncDataServices
{
    public class MessageBusClient(IConfiguration configuration) : IMessageBusClient, IAsyncDisposable
    {
        private readonly ConnectionFactory _factory = new()
        {
            HostName = configuration["RabbitMQHost"],
            Port = configuration.GetValue<int>("RabbitMQPort", 5672)
        };

        private IConnection? _connection;
        private IChannel? _channel;

        private Task RabbitMQ_ConnectionShutdownAsync(object? sender, ShutdownEventArgs e)
        {
            Console.WriteLine("--> RabbitMQ Connection Shutdown");
            return Task.CompletedTask;
        }
        private async Task SendMessage(string message)
        {
            var body = Encoding.UTF8.GetBytes(message);

            await _channel!.BasicPublishAsync(
                exchange: "trigger",
                routingKey: "",
                body: body);

            Console.WriteLine($"--> Message sent to Message Bus: {message}");
        }

        public async Task PublishNewPlatform(PlatformPublishedDto platformPublishedDto)
        {
            try
            {
                // Connection yaradırıq
                if (_connection == null || !_connection.IsOpen)
                {
                    _connection = await _factory.CreateConnectionAsync();

                    _connection.ConnectionShutdownAsync +=
                        RabbitMQ_ConnectionShutdownAsync;

                    Console.WriteLine("--> RabbitMQ Connection Created");
                }

                // Channel yaradırıq
                if (_channel == null || !_channel.IsOpen)
                {
                    _channel = await _connection.CreateChannelAsync();

                    // Fanout Exchange yaradırıq
                    await _channel.ExchangeDeclareAsync(
                        "trigger",
                        ExchangeType.Fanout);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not connect to Message Bus: {ex.Message}");
                throw;
            }

            // DTO-nu JSON-a çeviririk
            var message = JsonSerializer.Serialize(platformPublishedDto);

            // Mesajı RabbitMQ Exchange-ə göndəririk
            if (_channel is { IsOpen: true })
            {
                await SendMessage(message);
            }
            else
            {
                Console.WriteLine("--> Could not send message to Message Bus");
            }
        }
        public async ValueTask DisposeAsync()
        {
            Console.WriteLine("--> MessageBus Disposed");

            if (_channel is not null)
                await _channel.DisposeAsync();

            if (_connection is not null)
                await _connection.DisposeAsync();
        }
    }
}