using AutoMapper;
using CommandsService.Data;
using CommandsService.Dtos;
using CommandsService.Models;
using System.Text.Json;

namespace CommandsService.EventProcessing
{
    public class EventProcessor(IServiceScopeFactory serviceScopeFactory,
                                IMapper mapper) : IEventProcessor
    {
        public Task ProcessEventAsync(string message)
        {
           var eventType=DetermineEvent(message);

            switch (eventType)
            {
                case EventType.PlatformPublished:
                    AddPlatform(message);
                    break;
                default:
                    break;
            }
            return Task.CompletedTask;
        }

        private EventType DetermineEvent(string notificationMessage)
        {
            Console.WriteLine($"Processing event: {notificationMessage}");
            var eventType = JsonSerializer.Deserialize<GenericEventDto>(notificationMessage);
            
            switch(eventType.Event)
            {
                case "Platform_Published":
                    Console.WriteLine("Platform Published Event Detected");
                    return EventType.PlatformPublished;
                default:
                    Console.WriteLine("Could not determine the event type");
                    return EventType.Undetermined;
            }
        }
        private void AddPlatform(string platformPublishedMessage)
        {
          using var scope = serviceScopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<ICommandRepo>();
            var platformPublishedDto = JsonSerializer.Deserialize<PlatformPublisehDto>(platformPublishedMessage);
            try
            {
                var plat = mapper.Map<Platform>(platformPublishedDto);
                if(!repo.ExternalPlatformExists(plat.ExternalID))
                {
                    repo.CreatePlatform(plat);
                    repo.SaveChanges();
                    Console.WriteLine("Platform added");
                }
                else
                {
                    Console.WriteLine("Platform already exists");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not add platform: {ex.Message}");
            }
        }
    }
    enum EventType
    {
        PlatformPublished,
        Undetermined
    }
}
