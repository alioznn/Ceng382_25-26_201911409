using Catering.WebApi.Models;

namespace Catering.WebApi.Helpers;

/// <summary>
/// Validates selected option IDs against dynamic option groups without hard-coded categories.
/// </summary>
public static class MenuItemOptionSelectionValidator
{
    public static (bool Success, string? ErrorMessage, decimal UnitPrice) ValidateAndPrice(
        MenuItem menuItem,
        IReadOnlyList<int> selectedMenuItemOptionIds)
    {
        if (!menuItem.IsAvailable)
            return (false, "Menu item is not available.", 0);

        if (selectedMenuItemOptionIds.GroupBy(id => id).Any(g => g.Count() > 1))
            return (false, "Duplicate option selections are not allowed.", 0);

        foreach (var g in menuItem.OptionGroups)
        {
            if (g.Options.Count == 0)
                continue;
            if (g.MinSelections > g.Options.Count || g.MaxSelections < g.MinSelections || g.MinSelections < 0)
                return (false, $"Invalid rule configuration on option group '{g.Name}'.", 0);
        }

        MenuItemOption? FindOptionLocal(int optionId)
        {
            foreach (var g in menuItem.OptionGroups)
            {
                foreach (var o in g.Options)
                {
                    if (o.Id == optionId)
                        return o;
                }
            }

            return null;
        }

        foreach (var id in selectedMenuItemOptionIds)
        {
            var option = FindOptionLocal(id);
            if (option is null)
                return (false, "Selected option ids must belong to this menu item.", 0);

            var group = menuItem.OptionGroups.FirstOrDefault(gr => gr.Id == option.MenuItemOptionGroupId);
            if (group is null || !group.Options.Any(o => o.Id == id))
                return (false, "Selected option ids must belong to this menu item.", 0);
        }

        foreach (var g in menuItem.OptionGroups.OrderBy(x => x.DisplayOrder))
        {
            var picks = selectedMenuItemOptionIds.Count(id =>
            {
                var o = FindOptionLocal(id);
                return o?.MenuItemOptionGroupId == g.Id;
            });

            if (picks < g.MinSelections || picks > g.MaxSelections)
            {
                return (false,
                    $"Option group '{g.Name}' requires between {g.MinSelections} and {g.MaxSelections} selection(s); got {picks}.",
                    0);
            }
        }

        var optionDelta = selectedMenuItemOptionIds.Select(id => FindOptionLocal(id)!.PriceChange).Sum();
        return (true, null, menuItem.Price + optionDelta);
    }
}
