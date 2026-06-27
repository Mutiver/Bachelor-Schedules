using AffinityIT.Core.Models.Results;
using AffinityIT.Core.Models.Errors;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Infrastructure.ClientServices;
using Ajour.Clients.Authentication;
using Amazon.Runtime.Internal;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;

namespace AffinityIT.Services.Schedules.Infrastructure.Service;

public class JobHandlerClientService : IJobHandlerClientService
{
    private readonly IAuthenticationClient _authClient;
    private readonly ILogger<JobHandlerClientService> _logger;

    public JobHandlerClientService(IAuthenticationClient authClient, ILogger<JobHandlerClientService> logger)
    {
        _logger = logger;
        _authClient = authClient;
    }

    public async Task<Result> HttpPost(HttpJob job, CancellationToken cancellationToken = default)
    {
        using HttpClient _httpClient = new()
        {
            Timeout = job.Timeout
        };

        ErrorResponse? message = default;

        try
        {
            var token = await _authClient.GetServiceTokenAsync("schedules");

            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {token.Token}");

            var response = await _httpClient.PostAsync(job.Url, default);

            // 202 Accepted is not acceptable here, as we MUST ensure the job has been executed.
            if (response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent)
            {
                return Result.Success;
            }

            message = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing HTTP POST job to {Url}", job.Url);
            message = new ErrorResponse
            {
                StatusCode = HttpStatusCode.ServiceUnavailable,
                Message = ex.Message,
                InnerException = ex.InnerException
            };
        }

        return Result.Failure(new Error("HttpPost", message.StatusCode, message.Message, message.InnerException?.Message ?? "No Inner Exception"));
    }

    public async Task<Result<HttpResponseMessage>> HttpGet(HttpJob job, CancellationToken cancellationToken = default)
    {
        using HttpClient client = new()
        {
            Timeout = job.Timeout
        };

        ErrorResponse? message = default;

        try
        {
            var token = await _authClient.GetServiceTokenAsync("schedules");

            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token.Token}");

            var response = await client.GetAsync(job.Url);

            // 202 Accepted is not acceptable here, as we MUST ensure the job has been executed.
            if (response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent)
            {
                return response;
            }

            message = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing HTTP GET job to {Url}", job.Url);
            message = new ErrorResponse
            {
                StatusCode = HttpStatusCode.ServiceUnavailable,
                Message = ex.Message,
                InnerException = ex.InnerException
            };
        }

        return Result<HttpResponseMessage>.Failure(new Error("HttpGet", message.StatusCode, message.Message, message.InnerException?.Message ?? "No Inner Exception"));
    }
}
