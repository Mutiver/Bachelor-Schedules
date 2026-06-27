using AffinityIT.Services.Schedules.DTO.Schedules;
using AffinityIT.Services.Schedules.Services;
using Dapr;
using Microsoft.AspNetCore.Mvc;

namespace AffinityIT.Services.Schedules.Controllers.Events
{
    [ApiController]
    [ApiVersionNeutral]
    [Route("events/v1/[controller]")]
    [ApiExplorerSettings(GroupName = "events")]
    public class JobHandlerController(IJobHandlerService jobHandlerService, ILogger<JobHandlerController> logger) : ControllerBase
    {
        /// <summary>
        /// Endpoint for manually executing a scheduled job by it's ID
        /// </summary>
        /// <param name="executeJobDTO">DTO with id of the job to execute</param>
        /// <returns>Always returns a NoContent, see Logs for more information</returns>
        [HttpPost("manual-execution")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [Topic("pubsub", "schedules/v1/manual-execution")]
        public async Task<ActionResult> ManualJobExecution([FromBody] ExecuteJobDTO executeJobDTO)
        {
            try
            {
                await jobHandlerService.HandleJob(executeJobDTO.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while handling manual job execution for Job ID: {JobId}", executeJobDTO.Id);
            }
            return Ok();
        }
    }
}
