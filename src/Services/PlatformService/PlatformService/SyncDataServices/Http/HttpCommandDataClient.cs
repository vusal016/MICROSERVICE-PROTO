using PlatformService.Dtos;
using System.Text;
using System.Text.Json;

namespace PlatformService.SyncDataServices.Http
{
    public class HttpCommandDataClient(HttpClient httpClient, IConfiguration config) : ICommandDataClient
    {
        public async Task SendPlatformToCommand(PlatformReadDto plat)
        {
           using var httpContent = new StringContent(
                JsonSerializer.Serialize(plat),
                Encoding.UTF8, "application/json");

           using var response=await httpClient.PostAsync(config["CommandService"], httpContent);

            if(response.IsSuccessStatusCode)
                Console.WriteLine("Platform sent to Command service successfully.");
            else
                Console.WriteLine("Failed to send platform to Command service.");

            //Muasir yol:

            //var url = "http://localhost:5000/api/c/platforms";
            //await httpClient.PostAsJsonAsync(url, plat);
        }
    }
}