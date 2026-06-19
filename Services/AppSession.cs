using bookstore.Models.Entities;

namespace bookstore.Services;

public static class AppSession
{
    public static User? CurrentUser { get; set; }

    public static void Clear() => CurrentUser = null;
}
