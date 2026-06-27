using AffinityIT.Services.Schedules.Core.Enums;

namespace AffinityIT.Services.Schedules.Core.Entities;

public class Job
{
    /// <summary>
    /// ID of the scheduled job, used as unique name within Dapr Jobs
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// A more specific name for the job
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// A schedule expression defining when the job should run
    /// </summary>
    /// <remarks>Has to be formatted as a Cron(* * * * * *) or as a prefixed schedule as according to Dapr(@midnight, @monthly etc.)</remarks>
    public required string Schedule { get; set; }

    /// <summary>
    /// The data used for the job execution
    /// </summary>
    /// <remarks>Stored as a string in DB, but is a JsonElement in DTO's for better structure use in coding logic</remarks>
    public string? Data { get; set; }

    /// <summary>
    /// A optional number of times the job should repeat
    /// </summary>
    public int? Repeats { get; set; }

    /// <summary>
    /// A optional time to live for the job, after which it will be deleted
    /// </summary>
    public DateTimeOffset? Ttl { get; set; }

    #region Tracking
    /// <summary>
    /// A current status of a Job
    /// </summary>
    public LogType LogStatus { get; set; } = LogType.Undeclared;

    /// <summary>
    /// A timestamp of when the job was last executed
    /// </summary>
    public DateTime LastExecutedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// A guid to the potential User who created/updated the job
    /// </summary>
    public Guid? CreatedBy { get; set; }

    /// <summary>
    /// A timestamp of when the job was created/updated
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    #endregion
}