using AffinityIT.Core.Models;
using AffinityIT.Core.Models.Controllers;
using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;

namespace AffinityIT.Services.Schedules.Core.Infrastructure.Repositories;

public interface ISchedulesRepository
{
    Task Create(Job job, CancellationToken cancellationToken = default);
    Task<Result<Job>> Get(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResponse<Job>> GetPaged(QueryDTO query, CancellationToken cancellationToken = default);
    Task<PagedResponse<Log>> GetLogsPagedByJobId(Guid jobId, QueryDTO query, CancellationToken cancellationToken = default);
    Task<Result<Job>> Update(Job job, CancellationToken cancellationToken = default);
    Task Delete(Guid id, CancellationToken cancellationToken = default);
}
