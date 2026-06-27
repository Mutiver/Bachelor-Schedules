using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using AffinityIT.Services.Schedules.Core.Infrastructure.Repositories;
using AffinityIT.Core.Models.Errors.Types;
using Mapster;
using AffinityIT.Core.Models;
using AffinityIT.Core.Persistence.MongoDB.Extensions;
using AffinityIT.Core.Models.Controllers;

namespace AffinityIT.Services.Schedules.Infrastructure.Persistence;

public class SchedulesRepository : ISchedulesRepository
{
    private readonly IMongoCollection<Job> _schedulesCollection;
    private readonly IMongoCollection<Log> _logsCollection;
    private readonly ILogger<SchedulesRepository> _logger;
    private static FilterDefinitionBuilder<Job> JobFilterDef = Builders<Job>.Filter;
    private static SortDefinitionBuilder<Job> JobSortDef = Builders<Job>.Sort;
    private static FilterDefinitionBuilder<Log> LogFilterDef = Builders<Log>.Filter;
    private static SortDefinitionBuilder<Log> LogSortDef = Builders<Log>.Sort;

    public SchedulesRepository(IMongoDatabase db,  ILogger<SchedulesRepository> logger)
    {
        _schedulesCollection = db.GetCollection<Job>("schedules");
        _logsCollection = db.GetCollection<Log>("logs");
        _logger = logger;
    }

    public async Task Create(Job job, CancellationToken cancellationToken = default)
    {
        var insertOptions = new InsertOneOptions();
        try
        {
            await _schedulesCollection.InsertOneAsync(job, insertOptions, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while inserting a job with id: {id}", job.Id);
            throw;
        }
    }

    public async Task<Result<Job>> Get(Guid id, CancellationToken cancellationToken = default)
    {
        var filter = JobFilterDef.Eq(j => j.Id, id);

        var job = await _schedulesCollection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        if (job == null)
        {
            return new NotFoundError(id);
        }

        return job;
    }

    public async Task<PagedResponse<Job>> GetPaged(QueryDTO query, CancellationToken cancellationToken = default)
    {
        var filter = JobFilterDef.Empty;

        // Apply search filter if provided
        if (!string.IsNullOrEmpty(query.SearchTerm))
        {
            filter = JobFilterDef.Where(j => j.Name.ToLower().Contains(query.SearchTerm.ToLower()));
        }

        var sort = JobSortDef.Descending(j => j.LastExecutedAt);

        return await _schedulesCollection.PaginateAsync(filter, sort, query.Page, query.PageSize, cancellationToken);
    }

    public async Task<PagedResponse<Log>> GetLogsPagedByJobId(Guid jobId, QueryDTO query, CancellationToken cancellationToken = default)
    {
        var filter = LogFilterDef.Eq(l => l.JobId, jobId);

        // Apply search filter if provided
        if (!string.IsNullOrEmpty(query.SearchTerm))
        {
            filter &= LogFilterDef.Where(l => l.Message.ToLower().Contains(query.SearchTerm.ToLower()));
        }

        var sort = LogSortDef.Descending(l => l.LoggedAt);
        return await _logsCollection.PaginateAsync(filter, sort, query.Page, query.PageSize, cancellationToken);
    }

    public async Task<Result<Job>> Update(Job job, CancellationToken cancellationToken = default)
    {
        var filter = JobFilterDef.Eq(j => j.Id, job.Id);

        var update = Builders<Job>.Update
            .Set(j => j.Name, job.Name)
            .Set(j => j.Schedule, job.Schedule)
            .Set(j => j.Data, job.Data)
            .Set(j => j.Repeats, job.Repeats)
            .Set(j => j.Ttl, job.Ttl)
            .Set(j => j.CreatedBy, job.CreatedBy)
            .Set(j => j.CreatedAt, DateTime.Now);

        var result = await _schedulesCollection.FindOneAndUpdateAsync(filter, update, cancellationToken: cancellationToken);

        if (result is null)
        {
            return new NotFoundError(job.Id);
        }

        result = job.Adapt<Job>();

        return result;
    }

    public async Task Delete(Guid id, CancellationToken cancellationToken = default)
    {
        var jobFilter = JobFilterDef.Eq(j => j.Id, id);
        var logsFilter = LogFilterDef.Eq(l => l.JobId, id);

        // Delete associated logs to cleanup
        await _logsCollection.DeleteManyAsync(logsFilter, cancellationToken);

        var result = await _schedulesCollection.DeleteOneAsync(jobFilter, cancellationToken: cancellationToken);

        if (result.DeletedCount <= 0)
        {
            _logger.LogWarning("Failed to delete entity with id: {id}, because it doesnt exist.", id);
        }
    }
}
