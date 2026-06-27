using AffinityIT.Services.Schedules.Core.Enums;

namespace AffinityIT.Services.Schedules.Core.Entities;

public class Log
{
    /// <summary>
    /// ID of the job related to this log entry
    /// </summary>
    public required Guid JobId { get; init; }

    /// <summary>
    /// Tracks the state of the log, e.g. success, failure, error
    /// Used to determine the last known state of a job
    /// </summary>
    public LogType LogType { get; set; }

    /// <summary>
    /// A detailed message regarding the log entry
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Used for tracking to when the log entry was created
    /// </summary>
    public DateTime LoggedAt { get; set; } = DateTime.UtcNow;
}