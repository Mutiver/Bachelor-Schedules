using AffinityIT.Core.Persistence.MongoDB.Extensions;
using AffinityIT.Core.WebAPI;
using AffinityIT.Core.WebAPI.Extensions;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Infrastructure.ClientServices;
using AffinityIT.Services.Schedules.Core.Infrastructure.Repositories;
using AffinityIT.Services.Schedules.DTO.Schedules;
using AffinityIT.Services.Schedules.Infrastructure.Persistence;
using AffinityIT.Services.Schedules.Infrastructure.Persistence.Settings;
using AffinityIT.Services.Schedules.Infrastructure.Service;
using AffinityIT.Services.Schedules.Services;
using Ajour.Clients.Authentication;
using Ajour.Services.Hierarchy.Security.Extensions;
using Dapr.Jobs.Extensions;
using Mapster;

public class Configuration : ServiceConfiguration
{
    public override void ConfigureMapper(TypeAdapterConfig config)
    {
        config.AllowImplicitSourceInheritance = true;
        config.AllowImplicitDestinationInheritance = true;

        config.ForType<CreateJobDTO, Job>()
            .Ignore(d => d.Data);
        config.ForType<UpdateJobDTO, Job>()
            .Ignore(d => d.Data);
        config.ForType<Job, JobDTO>()
            .Ignore(d => d.Data);
    }


    public override void Configure(IApplicationBuilder app)
    {
        if (app is WebApplication webApp)
        {
            webApp.MapDaprScheduledJobHandler(async (string jobName, CancellationToken cancellationToken) =>
            {
                using var scope = webApp.Services.CreateScope();
                var handlerService = scope.ServiceProvider.GetRequiredService<IJobHandlerService>();

                var guid = Guid.Parse(jobName);

                await handlerService.HandleJob(guid, cancellationToken);
            });
        }
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddEventSwagger(Configuration);

        AddServices(services);
        AddInfrastructure(services);
        AddServiceClients(services);
        AddDapr(services);
        services.AddHierarchySecurity();
    }

    private static void AddServices(IServiceCollection services)
    {
        services.AddScoped<ISchedulesService, SchedulesService>();
        services.AddScoped<IJobHandlerService, JobHandlerService>();
    }

    private void AddInfrastructure(IServiceCollection services)
    {
        services.AddMongoDb(Configuration, _ => MongoSerialization.SetupMongo()).AddMongoClient();

        services.AddSingleton<ISchedulesRepository, SchedulesRepository>();
        services.AddSingleton<ISchedulesDaprService, SchedulesDaprService>();
        services.AddSingleton<IJobHandlerRepository, JobHandlerRepository>();
        services.AddScoped<IJobHandlerClientService, JobHandlerClientService>();
    }

    private static void AddServiceClients(IServiceCollection services)
    {
        services.AddServiceClient<IAuthenticationClient, AuthenticationClient>();
    }

    private static void AddDapr(IServiceCollection services)
    {
        services.AddDaprJobsClient();
    }
}