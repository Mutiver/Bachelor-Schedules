namespace AffinityIT.Services.Schedules.Core.Enums;
public enum LogType
{
    Undeclared = 0,

    /// <summary>
    /// For circumstances where the job never ran e.g. the MongoDB entity's missing cause of an incomplete deletion
    /// </summary>
    Error = 1,

    /// <summary>
    /// For when a job fails
    /// </summary>
    Failure = 2,

    /// <summary>
    /// For acknowledgement that a job succeeded
    /// </summary>
    Success = 3
}
