using AffinityIT.Core.Models.Errors;
using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Enums;
using AffinityIT.Services.Schedules.Core.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using System.Net;

namespace AffinityIT.Services.Schedules.Infrastructure.Persistence;

public class JobHandlerRepository : IJobHandlerRepository
{
    private readonly IMongoCollection<Job> _schedules;
    private readonly IMongoCollection<Log> _logs;
    private readonly ILogger<JobHandlerRepository> _logger;
    private static FilterDefinitionBuilder<Job> JobFilterDef = Builders<Job>.Filter;

    public JobHandlerRepository(IMongoDatabase db, ILogger<JobHandlerRepository> logger)
    {
        _schedules = db.GetCollection<Job>("schedules");
        _logs = db.GetCollection<Log>("logs");
        _logger = logger;
    }

    public async Task<Result<Job>> GetJob(Guid guid, CancellationToken cancellationToken = default)
    {
        var filter = JobFilterDef.Eq(j => j.Id, guid);

        var job = await _schedules.Find(filter).FirstOrDefaultAsync(cancellationToken);

        if (job is null)
        {
            return Result<Job>.Failure(new Error("Job not Found", HttpStatusCode.NotFound, "The specified job does not exist.", "Not Found"));
        }

        return job;
    }

    public async Task UpdateStatus(Guid guid, LogType logType, CancellationToken cancellationToken = default)
    {
        var filter = JobFilterDef.Eq(j => j.Id, guid);

        var update = Builders<Job>.Update
            .Set(j => j.LogStatus, logType)
            .Set(j => j.LastExecutedAt, DateTime.Now);

        await _schedules.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public async Task LogToDb(Log log, CancellationToken cancellationToken = default)
    {
        var insertOptions = new InsertOneOptions();
        await _logs.InsertOneAsync(log, insertOptions, cancellationToken);

        await UpdateStatus(log.JobId, log.LogType, cancellationToken);
    }

    public async Task<Result> DecRepeatsJob(Guid guid, CancellationToken cancellationToken = default)
    {
        var filter = JobFilterDef.Eq(j => j.Id, guid);
        var update = Builders<Job>.Update
            .Inc(j => j.Repeats, -1);

        await _schedules.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);

        return Result.Success;
    }
}
