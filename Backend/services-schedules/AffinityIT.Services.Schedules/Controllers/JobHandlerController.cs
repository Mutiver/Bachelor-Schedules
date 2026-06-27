using AffinityIT.Core.Services.Services;
using AffinityIT.Services.Schedules.DTO.Schedules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AffinityIT.Services.Schedules.Controllers;

[ApiController]
[Authorize("schedules:manager")]
[Route("api/v{version:apiVersion}/[controller]")]
public class JobHandlerController(IDaprPubsubService daprPubsubService) : ControllerBase
{
    /// <summary>
    /// Endpoint for manually executing a scheduled job by it's ID
    /// </summary>
    /// <param name="id">ID of the job</param>
    /// <returns>Always returns a NoContent, see Logs for more information</returns>
    [HttpPost("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> ManualJobExecution([FromRoute] Guid id)
    {
        await daprPubsubService.PublishEventAsync("pubsub", "schedules/v1/manual-execution", new ExecuteJobDTO { Id = id });
        return Accepted();
    }
}