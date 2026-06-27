using AffinityIT.Core.Models.Errors;
using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Infrastructure.ClientServices;
using Dapr;
using Dapr.Jobs;
using Dapr.Jobs.Models;

namespace AffinityIT.Services.Schedules.Infrastructure.Service;

public class SchedulesDaprService : ISchedulesDaprService
{
#pragma warning disable DAPR_JOBS // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
    private readonly DaprJobsClient _client;

    public SchedulesDaprService(DaprJobsClient client)
#pragma warning restore DAPR_JOBS // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
    {
        _client = client;
    }

    public async Task<Result> Create(Job job, CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.ScheduleJobAsync(
                $"{job.Id}",
                DaprJobSchedule.FromExpression(job.Schedule),
                repeats: job.Repeats,
                ttl: job.Ttl,
                cancellationToken: cancellationToken);

            return Result.Success;
        }
        catch (DaprException ex)
        {
            return Result.Failure(new Error("Dapr Exception", System.Net.HttpStatusCode.ServiceUnavailable, ex.InnerException!.Message, ex.Message));
        }
        catch (Exception ex)
        {
            return Result.Failure(new Error("Exception Caught", System.Net.HttpStatusCode.BadRequest, ex.InnerException!.Message, ex.Message));
        }
    }

    public async Task<Result> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.DeleteJobAsync($"{id}", cancellationToken: cancellationToken);
            return Result.Success;
        }
        catch (DaprException ex)
        {
            return Result.Failure(new Error("Dapr Exception", System.Net.HttpStatusCode.ServiceUnavailable, ex.InnerException!.Message, ex.Message));
        }
        catch (Exception ex)
        {
            return Result.Failure(new Error("Exception Caught", System.Net.HttpStatusCode.BadRequest, ex.InnerException!.Message, ex.Message));
        }
    }
}
