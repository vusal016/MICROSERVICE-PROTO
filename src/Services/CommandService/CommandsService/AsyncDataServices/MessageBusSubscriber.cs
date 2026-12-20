using CommandsService.EventProcessing;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace CommandsService.AsyncDataServices
{
    public class MessageBusSubscriber(IConfiguration configuration,
                                      IEventProcessor eventProcessor) : BackgroundService
    {
        // RabbitMQ Connection və Channel
        private IConnection _connection;
        private IChannel _channel;

        // Yaradacağımız Queue-nun adı
        private string _queueName;

        private async Task InitializeRabbitMq()
        {
            // RabbitMQ serverinin Host və Port məlumatlarını alırıq
            var factory = new ConnectionFactory()
            {
                HostName = configuration["RabbitMQHost"],
                Port = configuration.GetValue<int>("RabbitMQPort", 5672)
            };

            // RabbitMQ server ilə Connection yaradırıq
            _connection = await factory.CreateConnectionAsync();

            // Connection üzərindən Channel yaradırıq
            _channel = await _connection.CreateChannelAsync();

            // Publisher-dəki eyni Fanout Exchange-i elan edirik
            await _channel.ExchangeDeclareAsync(exchange: "trigger",
                                                type: ExchangeType.Fanout);

            // RabbitMQ-da yeni Queue yaradırıq və adını əldə edirik
            _queueName = (await _channel.QueueDeclareAsync()).QueueName;

            // Queue-nu trigger Exchange-ə bağlayırıq
            await _channel.QueueBindAsync(queue: _queueName,
                              exchange: "trigger",
                              routingKey: "");

            // Queue-nun adını konsola çıxarırıq
            Console.WriteLine($"-->Listening on queue: {_queueName}");

            // Connection bağlandıqda işləyəcək event-ə qoşuluruq
            _connection.ConnectionShutdownAsync += RabbitMQ_ConnectionShutdownAsync;
        }

        // RabbitMQ Connection bağlandıqda işləyir
        private async Task RabbitMQ_ConnectionShutdownAsync(object sender, ShutdownEventArgs @event)
        {
            Console.WriteLine("--> RabbitMQ Connection Shutdown");
        }

        // Subscriber bağlandıqda RabbitMQ resurslarını azad edirik
        public override void Dispose()
        {
            if (_channel.IsOpen)
            {
                _channel.CloseAsync();
                _connection.CloseAsync();
            }
        }

        // BackgroundService başladıqda avtomatik işləyir
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Servis dayandırılmaq üzrədirsə, exception yaradır
            stoppingToken.ThrowIfCancellationRequested();

            // RabbitMQ Connection, Channel, Exchange və Queue hazırlayırıq
            await InitializeRabbitMq();

            // Channel üzərindən mesajları qəbul edəcək Consumer yaradırıq
            var consumer = new AsyncEventingBasicConsumer(_channel);

            // Consumer-ə yeni mesaj gəldikdə bu event işləyir
            consumer.ReceivedAsync += (ModuleHandle, ea) =>
            {
                Console.WriteLine("Message received");

                // Gələn mesajın Body hissəsini əldə edirik
                var body = ea.Body;

                // Mesajı byte formatından string formatına çeviririk
                var notificationMessage = Encoding.UTF8.GetString(body.ToArray());

                // Mesajı emal olunması üçün EventProcessor-a ötürürük
                return eventProcessor.ProcessEventAsync(notificationMessage);
            };

            // Queue-nu dinləməyə başlayırıq və gələn mesajları Consumer-ə ötürürük
            // autoAck: true — mesaj avtomatik təsdiqlənir
            await _channel.BasicConsumeAsync(queue: _queueName,
                                    autoAck: true,
                                    consumer: consumer);
        }
    }
}