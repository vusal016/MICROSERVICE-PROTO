using CommandsService.EventProcessing;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace CommandsService.AsyncDataServices
{
    public class MessageBusSubscriber(IConfiguration configuration,
                                      IEventProcessor eventProcessor) : BackgroundService
    {
        private IConnection _connection;
        private IChannel _channel;
        private string _queueName;

        private async Task InitializeRabbitMq()
        {
            var factory = new ConnectionFactory()
            {
                HostName = configuration["RabbitMQHost"],
                Port = configuration.GetValue<int>("RabbitMQPort", 5672)
            };
            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();

            await _channel.ExchangeDeclareAsync(exchange: "trigger",
                                                type: ExchangeType.Fanout);
            _queueName = (await _channel.QueueDeclareAsync()).QueueName;

            await _channel.QueueBindAsync(queue: _queueName,
                              exchange: "trigger",
                              routingKey: "");

            Console.WriteLine($"-->Listening on queue: {_queueName}");
            _connection.ConnectionShutdownAsync += RabbitMQ_ConnectionShutdownAsync;
        }

        private async Task RabbitMQ_ConnectionShutdownAsync(object sender, ShutdownEventArgs @event)
        {
            Console.WriteLine("--> RabbitMQ Connection Shutdown");
        }

        public override void Dispose()
        {
            if (_channel.IsOpen)
            {
                _channel.CloseAsync();
                _connection.CloseAsync();
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            stoppingToken.ThrowIfCancellationRequested();
            InitializeRabbitMq();

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += (ModuleHandle, ea) =>
            {
                Console.WriteLine("Message received");
                var body = ea.Body;
                var notificationMessage = Encoding.UTF8.GetString(body.ToArray());

                return eventProcessor.ProcessEventAsync(notificationMessage);
            };
            await _channel.BasicConsumeAsync(queue: _queueName,
                                    autoAck: true,
                                    consumer: consumer);
        }
    }
}
