namespace DevWorkspaceLauncher;

/// <summary>
/// The order and visibility of the main window's tabs, by page id. The saved order comes first; a page
/// it doesn't know (one added in a later version) goes back to its default place, after the page
/// that precedes it by default. The start page cannot be hidden: it is where the window opens.
/// </summary>
public static class NavigationLayout
{
    public const string Start = "start";

    /// <summary>Every tab, in the default order.</summary>
    public static readonly IReadOnlyList<string> DefaultOrder =
        [Start, "activities", "workspaces", "rdp", "ssh", "actions", "networks", "tunnels", "all", "log"];

    /// <summary>Every known page once, in the saved order where there is one.</summary>
    public static List<string> Arrange(IReadOnlyList<string>? saved)
    {
        var order = (saved ?? [])
            .Where(id => DefaultOrder.Contains(id))
            .Distinct()
            .ToList();

        for (var i = 0; i < DefaultOrder.Count; i++)
        {
            var id = DefaultOrder[i];
            if (order.Contains(id))
            {
                continue;
            }

            var after = i == 0 ? -1 : order.IndexOf(DefaultOrder[i - 1]);
            order.Insert(after + 1, id);
        }

        return order;
    }

    /// <summary>The pages shown, in order.</summary>
    public static List<string> Visible(IReadOnlyList<string>? saved, IReadOnlyCollection<string>? hidden) =>
        Arrange(saved).Where(id => id == Start || hidden?.Contains(id) != true).ToList();

    /// <summary>
    /// The order after moving a page one place up (-1) or down (+1) among the visible pages: hidden pages
    /// keep their place, so showing one again puts it back where it was.
    /// </summary>
    public static List<string> Move(IReadOnlyList<string>? saved, IReadOnlyCollection<string>? hidden, string id, int direction)
    {
        var order = Arrange(saved);
        var visible = Visible(order, hidden);
        var at = visible.IndexOf(id);
        var to = at + Math.Sign(direction);
        if (at < 0 || to < 0 || to >= visible.Count)
        {
            return order;
        }

        var from = order.IndexOf(id);
        var target = order.IndexOf(visible[to]);
        order.RemoveAt(from);
        order.Insert(target, id);
        return order;
    }

    /// <summary>The hidden pages after hiding or showing one; the start page always stays visible.</summary>
    public static List<string>? SetHidden(IReadOnlyCollection<string>? hidden, string id, bool hide)
    {
        var result = (hidden ?? []).Where(page => page != id).ToList();
        if (hide && id != Start && DefaultOrder.Contains(id))
        {
            result.Add(id);
        }

        return result.Count > 0 ? result : null;
    }
}
