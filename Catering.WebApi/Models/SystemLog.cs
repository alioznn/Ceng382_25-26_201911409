using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Models;

public class SystemLog
{
    public int Id { get; set; }
    public LogEventType EventType { get; set; }
    public string Message { get; set; } = null!;
    public string? Details { get; set; }
    public int? AppUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public AppUser? AppUser { get; set; }
}
