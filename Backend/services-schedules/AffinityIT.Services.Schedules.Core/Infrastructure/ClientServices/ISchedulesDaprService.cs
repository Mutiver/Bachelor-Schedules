using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;

namespace AffinityIT.Services.Schedules.Core.Infrastructure.ClientServices;

public interface ISchedulesDaprService
{
    Task<Result> Create(Job job, CancellationToken cancellationToken = default);
    Task<Result> Delete(Guid id, CancellationToken cancellationToken = default);
}
