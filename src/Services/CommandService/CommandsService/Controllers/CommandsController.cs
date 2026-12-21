using AutoMapper;
using CommandsService.Data;
using CommandsService.Dtos;
using CommandsService.Models;
using Microsoft.AspNetCore.Mvc;

namespace CommandsService.Controllers
{
    //Butun metodlar eyni url baslangicinden istifade etdiyinden
    //class seviyyesinde route parametr yazilir
    [Route("api/c/platforms/{platformId}/[controller]")]
    [ApiController]
    public class CommandsController(ICommandRepo commandRepo, IMapper mapper) : ControllerBase
    {
        [HttpGet]
        public ActionResult<IEnumerable<CommandReadDto>> GetCommandsForPlatform(int platformId)
        {
            Console.WriteLine($"Hit GetCommandsForPlatform:{platformId}");
            if(!commandRepo.PlatformExists(platformId))
                return NotFound();
           
            var commands = commandRepo.GetCommandsForPlatform(platformId);
            return Ok(mapper.Map<IEnumerable<CommandReadDto>>(commands));
        }
        [HttpGet("{commandId}", Name = "GetCommandForPlatform")]
        public ActionResult<CommandReadDto> GetCommandForPlatform(int platformId, int commandId)
        {
            if(!commandRepo.PlatformExists(platformId))
                return NotFound();
            var command = commandRepo.GetCommand(platformId, commandId);
            if(command is null)
                return NotFound();
            return Ok(mapper.Map<CommandReadDto>(command));
        }

        [HttpPost]
        public ActionResult<CommandReadDto> CreateCommandForPlatform(int platformId, CommandCreateDto commandCreateDto)
        {
            if (!commandRepo.PlatformExists(platformId))
                return NotFound();
            var command = mapper.Map<Command>(commandCreateDto);
            commandRepo.CreateCommand(platformId, command);
            commandRepo.SaveChanges();
            var commandReadDto = mapper.Map<CommandReadDto>(command);
            return CreatedAtRoute(nameof(GetCommandForPlatform), new { platformId = platformId, commandId = commandReadDto.Id }, commandReadDto);
        }
    }
}