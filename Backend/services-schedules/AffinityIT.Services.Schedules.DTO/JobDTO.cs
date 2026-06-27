using AffinityIT.Services.Schedules.Core.Enums;
using System.Text.Json;

namespace AffinityIT.Services.Schedules.DTO.Schedules;

public sealed record JobDTO
{
    public Guid Id { get; set; }
    public required string Name { get; set; } // name-id
    public required string Schedule { get; set; }
    public JsonElement? Data { get; set; }
    public int? Repeats { get; set; }
    public DateTimeOffset? Ttl { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public LogType LogStatus { get; set; } = LogType.Undeclared;
    public DateTime LastExecutedAt { get; set; } = DateTime.UtcNow;
}
