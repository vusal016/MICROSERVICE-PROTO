using AutoMapper;
using CommandsService.Models;
using Grpc.Net.Client;
using PlatformService;

namespace CommandsService.SyncDataServices.Grpc
{
    public class PlatformDataClient(IConfiguration configuration, IMapper mapper) : IPlatformDataClient
    {
        public IEnumerable<Platform> ReturnAllPlatforms()
        {
            Console.WriteLine("--> Calling Platform GRPC");
            var channel = GrpcChannel.ForAddress(configuration["GrpcPlatform"]);
            var client = new GrpcPlatform.GrpcPlatformClient(channel);
            var request = new GetAllRequest();


            try
            {
                var apply = client.GetAllPlatforms(request);
                    return mapper.Map<IEnumerable<Platform>>(apply.Platforms);
            }
            catch (Exception ex)
            {

                Console.WriteLine($"--> Couldnot call GRPC server {ex.Message}");
                return null;
            }
        }
    }
}