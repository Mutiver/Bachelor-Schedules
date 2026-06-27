using System.Text.Json;

namespace AffinityIT.Services.Schedules.DTO.Schedules;

public sealed record UpdateJobDTO
{
    public required string Name { get; set; }
    public required string Schedule { get; set; }
    public required JsonElement Data { get; set; }
    public int? Repeats { get; set; }
    public DateTimeOffset? Ttl { get; set; }
}
 