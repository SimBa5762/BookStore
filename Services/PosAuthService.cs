using bookstore.DB;
using bookstore.Helpers;
using bookstore.Security;
using bookstore.Services;

namespace bookstore.Services;

public static class PosAuthService
{
    public static bool VerifyManagerCredentials(string login, string password)
    {
        var user = UserRepository.Authenticate(login, password);
        if (user?.Role is null || !user.IsActive)
            return false;

        return user.Role.Name is RoleNames.Manager or RoleNames.Owner;
    }

    public static bool VerifyUnlockPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            return false;

        var current = AppSession.CurrentUser;
        if (current is not null && PasswordHasher.Verify(password, current.PasswordHash))
            return true;

        foreach (var user in AppDataStore.Users)
        {
            if (!user.IsActive || user.Role is null)
                continue;

            if (user.Role.Name is not (RoleNames.Manager or RoleNames.Owner))
                continue;

            if (PasswordHasher.Verify(password, user.PasswordHash))
                return true;
        }

        return false;
    }
}
