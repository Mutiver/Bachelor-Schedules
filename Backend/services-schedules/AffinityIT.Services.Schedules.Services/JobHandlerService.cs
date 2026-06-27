using AffinityIT.Core.Models.Errors;
using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Enums;
using AffinityIT.Services.Schedules.Core.Infrastructure.ClientServices;
using AffinityIT.Services.Schedules.Core.Infrastructure.Repositories;
using AffinityIT.Services.Schedules.DTO.Schedules;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;

namespace AffinityIT.Services.Schedules.Services;

public interface IJobHandlerService
{
    Task<Result> HandleJob(Guid guid, CancellationToken cancellationToken = default, int? retries = null);
}

public class JobHandlerService(IJobHandlerRepository jobHandlerRepository, ISchedulesRepository schedulesRepository, IJobHandlerClientService jobHandlerClientService, ISchedulesDaprService schedulesDaprService) : IJobHandlerService
{
    /// <summary>
    /// Method for handling jobs based on their type
    /// </summary>
    /// <param name="guid">Id of the job to handle</param>
    /// <param name="cancellationToken">Cancellation Token for cancelling job</param>
    /// <param name="retries">Value for how many times the job has been retried, gets set by jobs of type "retry"</param>
    /// <returns>Returns are there for retries only, if success, retryjob gets deleted</returns>
    public async Task<Result> HandleJob(Guid guid, CancellationToken cancellationToken = default, int? retries = null)
    {
        Log log = null;
        var jobResult = await jobHandlerRepository.GetJob(guid, cancellationToken);

        if (jobResult.IsFailure)
        {
            log = new Log
            {
                JobId = guid,
                LogType = LogType.Error,
                Message = jobResult.Error.Message
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);
            return jobResult;
        }

        var job = jobResult.Value;

        var data = JsonNode.Parse(job.Data)!.AsObject();

        if (data.Count == 0)
        {
            log = new()
            {
                JobId = guid,
                LogType = LogType.Error,
                Message = "JobData is empty"
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);
            return Result.Failure(new Error("JobData is empty", HttpStatusCode.NotFound, "JobData need to contain data", "No Data"));
        }
        var type = data.First().Value;

        // Incase of a retry schedule, call the original job
        if (type?.ToString() == "retry")
        {
            await RetryJob(job, cancellationToken);
            return Result.Success;
        }

        // Needs to be initialized outside the switch to avoid "use of unassigned local variable" errors.
        HttpJob jobData = null;
        Result result = null;
        Result<HttpResponseMessage> httpResult = null;

        switch (type?.ToString())
        {
            case "test":
                result = await TestJob(job, data, cancellationToken);
                break;
            case "httppost":
                result = await HttpPostJob(job, data, retries, cancellationToken);
                break;
            case "httpget":
                result = await HttpGetJob(job, data, retries, cancellationToken);
                break;
            default:
                log = new Log
                {
                    JobId = guid,
                    LogType = LogType.Error,
                    Message = "Invalid Type"
                };
                await jobHandlerRepository.LogToDb(log, cancellationToken);
                result = Result.Success;
                break;
        }

        // If job failed, start a retry job
        if (result.IsFailure && retries == null)
        {
            await CreateRetrySchedule(job, cancellationToken);
        }

        return result;
    }

    public async Task<Result> TestJob(Job job, JsonObject data, CancellationToken cancellationToken = default)
    {
        Log log = new()
        {
            JobId = job.Id,
            LogType = LogType.Success,
            Message = data["message"]!.ToString()
        };
        await jobHandlerRepository.LogToDb(log, cancellationToken);
        return Result.Success;
    }

    public async Task<Result> HttpPostJob(Job job, JsonObject data, int? retries = null, CancellationToken cancellationToken = default)
    {
        HttpJob jobData = new()
        {
            Url = data["url"]!.ToString()
        };
        if (data["timeout"] is JsonValue || retries != null)
        {
            // If retries parameter is provided, it takes precedence over the value in data
            jobData.Timeout = TimeSpan.FromMinutes(retries == null ? double.Parse(data["timeout"]!.ToString()) : retries.Value * 5 - 5); // Each retry increases timeout by 5 minutes
        }

        var result = await jobHandlerClientService.HttpPost(jobData, cancellationToken);

        Log log = null;
        if (result.IsFailure)
        {
            log = new()
            {
                JobId = job.Id,
                LogType = LogType.Failure,
                Message = result.Error.Message
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);
            return Result.Failure(result.Error);
        }
        else
        {
            log = new()
            {
                JobId = job.Id,
                LogType = LogType.Success,
                Message = "Job has been successfully executed"
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);
            return Result.Success;
        }
    }

    public async Task<Result> HttpGetJob(Job job, JsonObject data, int? retries = null, CancellationToken cancellationToken = default)
    {
        HttpJob jobData = new()
        {
            Url = data["url"]!.ToString()
        };
        if (data["timeout"] is JsonValue || retries != null)
        {
            // If retries parameter is provided, it takes precedence over the value in data
            jobData.Timeout = TimeSpan.FromMinutes(retries == null ? double.Parse(data["timeout"]!.ToString()) : retries.Value * 5 + 5); // Each retry increases timeout by 5 minutes
        }

        var result = await jobHandlerClientService.HttpGet(jobData, cancellationToken);

        Log log = null;
        if (result.IsFailure)
        {
            log = new()
            {
                JobId = job.Id,
                LogType = LogType.Failure,
                Message = result.Error.Message
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);
            return Result.Failure(result.Error);
        }
        else
        {
            log = new()
            {
                JobId = job.Id,
                LogType = LogType.Success,
                Message = await result.Value.Content.ReadAsStringAsync()
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);
            return Result.Success;
        }
    }

    public async Task RetryJob(Job job, CancellationToken cancellationToken = default)
    {
        await jobHandlerRepository.DecRepeatsJob(job.Id, cancellationToken);
        var data = JsonNode.Parse(job.Data)!.AsObject();

        var jobRepeats = 6 - job.Repeats;
        var retryResult = await HandleJob(data["originalJobId"]!.GetValue<Guid>(), cancellationToken, jobRepeats);

        // Initialized early to avoid initializing multiple Logs
        Log log = null;

        if (retryResult.IsSuccess)
        {
            log = new()
            {
                JobId = data["originalJobId"]!.GetValue<Guid>(),
                LogType = LogType.Success,
                Message = "Retry job succeeded after: " + jobRepeats + " retries"
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);

            log = new()
            {
                JobId = job.Id,
                LogType = LogType.Success,
                Message = "Retry success for job: " + data["originalJobId"]!.GetValue<Guid>()
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);

            // Delete the retry job after success
            await schedulesRepository.Delete(job.Id, cancellationToken);
        }
        else
        {
            log = new()
            {
                JobId = job.Id,
                LogType = LogType.Failure,
                Message = "Retry job failed at attempt: " + jobRepeats + "\n Error: " + retryResult.Error.Message
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);
        }

        if (job.Repeats <= 0)
        {
            log = new()
            {
                JobId = data["originalJobId"]!.GetValue<Guid>(),
                LogType = LogType.Error,
                Message = "Max retries reached for job \nRetry job guid : " + job.Id
            };
            await jobHandlerRepository.LogToDb(log, cancellationToken);

            // Delete the retry job after max retries reached
            await schedulesRepository.Delete(job.Id, cancellationToken);
        }
        return;
    }

    public async Task CreateRetrySchedule(Job job, CancellationToken cancellationToken = default)
    {
        // Don't create retry jobs for jobs running multiple times an hour
        if (job.Schedule[3] == '/')
        {
            return;
        }
        Job retryJob = new()
        {
            Id = Guid.NewGuid(),
            Name = "Retry - " + job.Name,
            Schedule = "0 0/15 * * * *",
            Data = JsonSerializer.Serialize(new
            {
                type = "retry",
                originalJobId = job.Id
            }),
            Repeats = 5
        };

        await schedulesRepository.Create(retryJob, cancellationToken);
        await schedulesDaprService.Create(retryJob, cancellationToken);
    }
}
