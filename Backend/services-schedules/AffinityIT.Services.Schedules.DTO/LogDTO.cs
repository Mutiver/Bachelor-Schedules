using AffinityIT.Services.Schedules.Core.Enums;

namespace AffinityIT.Services.Schedules.DTO.Schedules;

public sealed record LogDTO
{
    public Guid JobId { get; init; }
    public LogType LogType { get; init; }
    public string? Message { get; init; }
    public DateTime LoggedAt { get; init; }
}
