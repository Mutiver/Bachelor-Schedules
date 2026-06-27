using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Enums;

namespace AffinityIT.Services.Schedules.Core.Infrastructure.Repositories;

public interface IJobHandlerRepository
{
    Task<Result<Job>> GetJob(Guid guid, CancellationToken cancellationToken = default);
    Task UpdateStatus(Guid guid, LogType logType, CancellationToken cancellationToken = default);
    Task LogToDb(Log log, CancellationToken cancellationToken = default);
    Task<Result> DecRepeatsJob(Guid guid, CancellationToken cancellationToken = default);
}
