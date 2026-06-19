using bookstore.Models.Entities;
using bookstore.Services;

namespace bookstore.Helpers;

public static class AuthRouting
{
    private static readonly HashSet<string> AdminRoles =
    [
        RoleNames.Owner,
        RoleNames.Manager
    ];

    public static bool IsAdminUser(User user) =>
        user.Role?.Name is { } role && AdminRoles.Contains(role);
}
