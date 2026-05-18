using Catering.WebApi.Data;
using Catering.WebApi.Models;
using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Helpers;

public static class SystemLogAudit
{
    public static void Append(AppDbContext db, LogEventType type, string message, string? details, int? appUserId)
    {
        db.SystemLogs.Add(new SystemLog
        {
            EventType = type,
            Message = message,
            Details = details,
            AppUserId = appUserId,
            CreatedAtUtc = DateTime.UtcNow
        });
    }
}
