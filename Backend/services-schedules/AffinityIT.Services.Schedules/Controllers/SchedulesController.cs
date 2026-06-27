using AffinityIT.Core.Models.Controllers;
using AffinityIT.Core.Models.Errors.Types;
using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.DTO.Schedules;
using AffinityIT.Services.Schedules.Services;
using Ajour.Services.Hierarchy.Security.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AffinityIT.Services.Schedules.Controllers;

[ApiController]
[Authorize("schedules:manager")]
[Route("api/v{version:apiVersion}/[controller]")]
public class SchedulesController(ISchedulesService schedulesService) : ControllerBase
{
    /// <summary>
    /// Schedules a new job
    /// </summary>
    /// <param name="jobDTO">Details on the job to be created</param>
    /// <param name="cancellationToken">A token to cancel the operation</param>
    /// <returns>The details on newly created job</returns>
    /// <response code="201">Job created successfully</response>
    /// <response code="400">Invalid job schedule</response>
    /// <response code="503">Dapr service is unavailable</response>
    [HttpPost]
    [Authorize("schedules:manager")]
    [ProducesResponseType(typeof(JobDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BadRequestError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ServiceUnavailableError), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<JobDTO>> Create(CreateJobDTO jobDTO, CancellationToken cancellationToken)
    {
        var createdBy = this.GetUserId() ?? Guid.Empty;
        var created = await schedulesService.Create(jobDTO, createdBy, cancellationToken);

        return Ok(created);
    }

    /// <summary>
    /// Retrieves details of a scheduled job by its ID
    /// </summary>
    /// <param name="id">ID of the job to be retrieved</param>
    /// <param name="cancellationToken">A token to cancel the operation</param>
    /// <returns>The details of the chosen Job</returns>
    /// <response code="200">Job retrieved successfully</response>
    /// <response code="404">Job with given ID was not found</response>
    [HttpGet("{id:guid}")]
    [Authorize("schedules:readonly")]
    [ProducesResponseType(typeof(JobDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(NotFoundError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Result<JobDTO>>> Get([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var job = await schedulesService.Get(id, cancellationToken);

        return Ok(job);
    }

    /// <summary>
    /// Retrieves a paged list of scheduled jobs
    /// </summary>
    /// <param name="query">Query for which jobs to retrieve</param>
    /// <param name="cancellationToken">A token to cancel the operation</param>
    /// <returns>A paginated List of scheduled jobs according to Query</returns>
    [HttpGet]
    [Authorize("schedules:readonly")]
    [ProducesResponseType(typeof(List<JobDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Result<List<JobDTO>>>> GetPaged([FromQuery] QueryDTO query, CancellationToken cancellationToken)
    {
        var result = await schedulesService.GetPaged(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Retrieves a paged list of logs for a scheduled job by its ID
    /// </summary>
    /// <param name="id">ID of the job to retrieve logs for</param>
    /// <param name="query">Query for which logs to retrieve</param>
    /// <param name="cancellationToken">A token to cancel the operation</param>
    /// <returns>A paginated List of logs for the specified job</returns>
    [HttpGet("{jobId:guid}/logs")]
    [Authorize("schedules:readonly")]
    [ProducesResponseType(typeof(List<LogDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Result<List<LogDTO>>>> GetLogsPagedByJobId([FromRoute] Guid jobId, [FromQuery] QueryDTO query, CancellationToken cancellationToken)
    {
        var result = await schedulesService.GetLogsPagedByJobId(jobId, query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Updates an existing scheduled job
    /// </summary>
    /// <param name="id">ID of the job to be updated</param>
    /// <param name="dto">Details to be replaced on the chosen job</param>
    /// <param name="cancellationToken">A token to cancel the operation</param>
    /// <returns>The details on the updated job</returns>
    /// <response code="200">Job updated successfully</response>
    /// <response code="400">Invalid job schedule</response>
    /// <response code="404">Job with given ID was not found</response>
    /// <response code="503">Dapr service is unavailable</response>
    [HttpPut("{id:guid}")]
    [Authorize("schedules:manager")]
    [ProducesResponseType(typeof(JobDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BadRequestError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(NotFoundError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ServiceUnavailableError), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<Result<JobDTO>>> Update([FromRoute] Guid id, [FromBody] UpdateJobDTO dto, CancellationToken cancellationToken)
    {
        var updatedBy = this.GetUserId() ?? Guid.Empty;

        var job = await schedulesService.Update(id, updatedBy, dto, cancellationToken);

        return Ok(job);
    }

    /// <summary>
    /// Deletes a scheduled job by it's ID
    /// </summary>
    /// <param name="id">ID of the job to be deleted</param>
    /// <param name="cancellationToken">A token to cancel the operation</param>
    /// <returns>A 204 statuscode when Job doesn't exist</returns>
    /// <response code="204">Job deleted successfully</response>
    [HttpDelete("{id:guid}")]
    [Authorize("schedules:manager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Delete([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        await schedulesService.Delete(id, cancellationToken);

        return NoContent();
    }
}
