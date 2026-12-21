using CommandsService.Models;
using CommandsService.SyncDataServices.Grpc;

namespace CommandsService.Data
{
    public static class PrepDb
    {
        // Database-ə ilkin məlumatların əlavə edilməsi üçün istifadə olunur.
        public static void PrepPopulation(IApplicationBuilder applicationBuilder)
        {
            // DI container-dən yeni Scope yaradılır.
            // Scoped servis və DbContext-ləri istifadə etmək üçün lazımdır.
            using var serviceScope = applicationBuilder.ApplicationServices.CreateScope();

            // DI container-dən IPlatformDataClient servisi əldə edilir.
            // Bu servis gRPC vasitəsilə PlatformService ilə əlaqə yaradır.
            var grpcClient = serviceScope.ServiceProvider.GetRequiredService<IPlatformDataClient>();

            // gRPC vasitəsilə PlatformService-dən bütün platformalar əldə edilir.
            var platforms = grpcClient.ReturnAllPlatforms();

            // ICommandRepo servisi əldə edilir və platformalar SeedData metoduna ötürülür.
            SeedData(serviceScope.ServiceProvider.GetRequiredService<ICommandRepo>(), platforms);
        }

        // PlatformService-dən gələn məlumatları CommandsService database-inə əlavə edir.
        private static void SeedData(ICommandRepo repo, IEnumerable<Platform> platforms)
        {
            Console.WriteLine("--> Seeding data");

            // Gələn bütün platformalar bir-bir yoxlanılır.
            foreach (var platform in platforms)
            {
                // Platformanın ExternalID-si CommandsService database-ində yoxdursa...
                if (!repo.ExternalPlatformExists(platform.ExternalID))
                {
                    // Platforma lokal database-ə əlavə edilir.
                    repo.CreatePlatform(platform);
                }

                // Edilən dəyişikliklər database-ə yadda saxlanılır.
                repo.SaveChanges();
            }
        }
    }
}