using bookstore.DB;

namespace bookstore.Services;

public static class AuditLogService
{
    public static void Log(string action, int? userId = null)
    {
        var resolvedUserId = userId ?? AppSession.CurrentUser?.UserId;
        if (resolvedUserId is null or 0 || string.IsNullOrWhiteSpace(action))
            return;

        AuditLogRepository.Add(resolvedUserId.Value, action);
    }
}
