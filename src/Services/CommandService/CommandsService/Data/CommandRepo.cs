using CommandsService.Models;

namespace CommandsService.Data
{
    public class CommandRepo(AppDbContext context) : ICommandRepo
    {
        public void CreateCommand(int platformId, Command command)
        {
            if(command is null)
                throw new ArgumentNullException(nameof(command));

            var platform = context.Platforms.FirstOrDefault(p => p.Id == platformId);
            if(platform is null)
                throw new ArgumentNullException(nameof(platform));

            platform.Commands.Add(command);
        }

        public void CreatePlatform(Platform plat)
        {
            context.Platforms.Add(plat);
        }


        public IEnumerable<Platform> GetAllPlatforms()
        {
           return context.Platforms.ToList();
        }

        public Command GetCommand(int platformId, int commandId)
        {
            return context.Commands.FirstOrDefault(c => c.PlatformId == platformId && c.Id == commandId);
        }

        public IEnumerable<Command> GetCommandsForPlatform(int platformId)
        {
           return context.Commands.Where(c => c.PlatformId == platformId).OrderBy(c => c.Platform.Name);
        }

        public bool PlatformExists(int platformId)
        {
            return context.Platforms.Any(p => p.Id == platformId);
        }
        public bool ExternalPlatformExists(int externalPlatformId)
        {
            return context.Platforms.Any(p => p.ExternalID == externalPlatformId);
        }

        public bool SaveChanges()
        {
           return(context.SaveChanges() >= 0);
        }
    }
}
