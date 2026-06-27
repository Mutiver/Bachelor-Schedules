using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;

namespace AffinityIT.Services.Schedules.Core.Infrastructure.ClientServices;

public interface IJobHandlerClientService
{
    Task<Result> HttpPost(HttpJob job, CancellationToken cancellationToken = default);
    Task<Result<HttpResponseMessage>> HttpGet(HttpJob job, CancellationToken cancellationToken = default);
}
