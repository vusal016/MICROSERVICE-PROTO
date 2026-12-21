using Microsoft.EntityFrameworkCore;
using PlatformService.AsyncDataServices;
using PlatformService.Data;
using PlatformService.Profiles;
using PlatformService.SyncDataServices.Grpc;
using PlatformService.SyncDataServices.Http;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();


builder.Services.AddScoped<IPlatformRepo, PlatformRepo>();

//HttpFactory isledirik ki HttpMessageHandleri her defe yaratmayaq.
//Ozu arxada HttpClienti yaradir ve Handelri pooldan istifade edir.
builder.Services.AddHttpClient<ICommandDataClient, HttpCommandDataClient>();

builder.Services.AddAutoMapper(cfg => cfg.AddProfile<PlatformProfile>());

builder.Services.AddSingleton<IMessageBusClient, MessageBusClient>();

builder.Services.AddGrpc();

Console.WriteLine($"Command Service endpoint");
switch (builder.Environment.EnvironmentName)
{
    case "Development":
        //Inmeomory Database:
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase("InMem"));
        break;
    case "Production":
        Console.WriteLine("--->Using SqlServer");
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("PlatformsConn")));
        break;
    default:
        break;
}
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseHttpsRedirection();

app.UseAuthorization();

PrepDb.PrepPopulation(app, builder.Environment.IsProduction());

app.MapControllers();

//Grpc servisini qeyd edirik ki, client onu tapa bilsin.
app.MapGrpcService<GrpcPlatformService>();

app.Run();