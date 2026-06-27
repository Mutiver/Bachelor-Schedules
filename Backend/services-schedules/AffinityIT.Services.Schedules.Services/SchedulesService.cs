using AffinityIT.Core;
using AffinityIT.Core.Models;
using AffinityIT.Core.Models.Controllers;
using AffinityIT.Core.Models.Errors;
using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Infrastructure.ClientServices;
using AffinityIT.Services.Schedules.Core.Infrastructure.Repositories;
using AffinityIT.Services.Schedules.DTO.Schedules;
using Dapr.Jobs.Models;
using Mapster;
using System.Net;
using System.Text.Json;


namespace AffinityIT.Services.Schedules.Services;

public interface ISchedulesService
{
    Task<Result<JobDTO>> Create(CreateJobDTO job, Guid createdBy, CancellationToken cancellationToken = default);
    Task<Result<JobDTO>> Get(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResponse<JobDTO>> GetPaged(QueryDTO query, CancellationToken cancellationToken = default);
    Task<PagedResponse<LogDTO>> GetLogsPagedByJobId(Guid jobId, QueryDTO query, CancellationToken cancellationToken = default);
    Task<Result<JobDTO>> Update(Guid id, Guid updatedBy, UpdateJobDTO dto, CancellationToken cancellationToken);
    Task Delete(Guid id, CancellationToken cancellationToken = default);
}

public class SchedulesService(ISchedulesRepository schedulesRepository, ISchedulesDaprService schedulesDaprService) : ISchedulesService
{
    public async Task<Result<JobDTO>> Create(CreateJobDTO request, Guid createdBy, CancellationToken cancellationToken = default)
    {
        var tempSchedule = DaprJobSchedule.FromExpression(request.Schedule);

        // Validate schedule, must be either cron or prefixed period expression, Dapr fails if schedule is invalid
        if (!(tempSchedule.IsCronExpression || tempSchedule.IsPrefixedPeriodExpression))
        {
            return Result<JobDTO>.Failure(new Error("Invalid Schedule", HttpStatusCode.BadRequest, "Schedule is invalid. Use a prefixed schedule like '@midnight', or use a Cron-Expression: '* * * * * *'", "Invalid Value"));
        }
        if (tempSchedule.IsCronExpression)
        {
            request.Schedule = "0" + request.Schedule.Substring(1);
        }
        
        Job job = request.Adapt<Job>();

        job.Data = request.Data.GetRawText();
        job.CreatedBy = createdBy;
        job.Id = Guid.NewGuid();

        var result = await schedulesDaprService.Create(job, cancellationToken);
        if (result.IsFailure)
        {
            return result.Error;
        }

        await schedulesRepository.Create(job, cancellationToken);


        var jobDTO = job.Adapt<JobDTO>();
        if (job.Data is not null)
        {
            jobDTO.Data = JsonSerializer.Deserialize<JsonElement>(job.Data);
        }

        return jobDTO;
    }

    public async Task<Result<JobDTO>> Get(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await schedulesRepository.Get(id, cancellationToken);

        var jobResult = result.AdaptResult<JobDTO>();

        if (!jobResult.IsSuccess)
        {
            return jobResult;
        }

        if (result.Value.Data is not null)
        {
            jobResult.Value.Data = JsonSerializer.Deserialize<JsonElement>(result.Value.Data!);
        }

        return jobResult;
    }

    public async Task<PagedResponse<JobDTO>> GetPaged(QueryDTO query, CancellationToken cancellationToken = default)
    {
        var pagedResponse = await schedulesRepository.GetPaged(query, cancellationToken);

        return pagedResponse.Adapt<PagedResponse<JobDTO>>();
    }

    public async Task<PagedResponse<LogDTO>> GetLogsPagedByJobId(Guid jobId, QueryDTO query, CancellationToken cancellationToken = default)
    {
        var pagedResponse = await schedulesRepository.GetLogsPagedByJobId(jobId, query, cancellationToken);

        return pagedResponse.Adapt<PagedResponse<LogDTO>>();
    }

    public async Task<Result<JobDTO>> Update(Guid id, Guid updatedBy, UpdateJobDTO dto, CancellationToken cancellationToken)
    {
        var updatedJob = dto.Adapt<Job>();
        updatedJob.Id = id; 
        updatedJob.CreatedBy = updatedBy;
        updatedJob.CreatedAt = DateTime.Now;

        var tempSchedule = DaprJobSchedule.FromExpression(dto.Schedule);

        if (!(tempSchedule.IsCronExpression || tempSchedule.IsPrefixedPeriodExpression))
        {
            return Result<JobDTO>.Failure(new Error("Invalid Schedule", HttpStatusCode.BadRequest, "Schedule is invalid. Use a prefixed schedule like '@midnight', or use a Cron-Expression: '* * * * * *'", "Invalid Value"));
        }
        if (tempSchedule.IsCronExpression)
        {
            updatedJob.Schedule = "0" + updatedJob.Schedule.Substring(1);
        }

        updatedJob.Data = dto.Data.GetRawText();

        // updating Dapr Schedules uses exact same logic as Create - It just overrides existing with same name (guid)
        var daprResult = await schedulesDaprService.Create(updatedJob, cancellationToken);
        if (daprResult.IsFailure)
        {
            return daprResult.Error;
        }

        var repoResult = await schedulesRepository.Update(updatedJob, cancellationToken);
        if (repoResult.IsFailure)
        {
            return repoResult.Error;
        }

        var updatedJobDTO = repoResult.AdaptResult<JobDTO>();
        if (updatedJob.Data is not null)
        {
            updatedJobDTO.Value.Data = JsonSerializer.Deserialize<JsonElement>(updatedJob.Data);
        }

        return updatedJobDTO;
    }

    public async Task Delete(Guid id, CancellationToken cancellationToken = default)
    {
        await schedulesRepository.Delete(id, cancellationToken);
        await schedulesDaprService.Delete(id, cancellationToken);
    }
}
