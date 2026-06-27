namespace AffinityIT.Services.Schedules.Core.Entities;

public sealed record HttpJob
{
    /// <summary>
    /// Url of the HTTP endpoint to call
    /// </summary>
    public required string Url { get; set; }

    /// <summary>
    /// A timeout for the HTTP request, default is 4 minutes, but can be set as needed
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(4);
}
