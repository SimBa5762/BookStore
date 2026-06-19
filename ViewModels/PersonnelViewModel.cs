using System.Collections.ObjectModel;
using bookstore.Helpers;
using bookstore.Models;
using bookstore.Services;

namespace bookstore.ViewModels;

public class PersonnelViewModel
{
    public ObservableCollection<PersonnelRow> Personnel { get; } = [];

    public ObservableCollection<string> RoleFilters { get; } =
    [
        "Усі ролі", RoleNames.Owner, RoleNames.Manager, RoleNames.Seller
    ];

    public void ReloadFromStore(string? search = null, string? roleFilter = null)
    {
        Personnel.Clear();

        foreach (var user in AppDataStore.Users.OrderBy(u => u.FullName))
        {
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                if (!user.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) &&
                    !user.Login.Contains(term, StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            if (!string.IsNullOrWhiteSpace(roleFilter) &&
                roleFilter != "Усі ролі" &&
                !string.Equals(user.Role?.Name, roleFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            Personnel.Add(new PersonnelRow
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Login = user.Login,
                RoleName = user.Role?.Name ?? string.Empty,
                IsActive = user.IsActive
            });
        }
    }
}
