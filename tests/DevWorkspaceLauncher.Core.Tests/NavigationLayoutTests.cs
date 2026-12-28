namespace DevWorkspaceLauncher.Tests;

public class NavigationLayoutTests
{
    [Fact]
    public void Without_a_saved_order_uses_the_default()
    {
        Assert.Equal(NavigationLayout.DefaultOrder, NavigationLayout.Arrange(null));
        Assert.Equal(["start", "activities", "workspaces", "rdp", "ssh", "actions", "networks", "tunnels", "all", "log"], NavigationLayout.DefaultOrder);
    }

    [Fact]
    public void Keeps_the_saved_order_and_drops_unknown_or_repeated_pages()
    {
        var order = NavigationLayout.Arrange(["log", "start", "gone", "log", "ssh", "rdp", "activities", "workspaces", "actions", "networks", "tunnels", "all"]);

        Assert.Equal(["log", "start", "ssh", "rdp", "activities", "workspaces", "actions", "networks", "tunnels", "all"], order);
    }

    [Fact]
    public void A_page_missing_from_the_saved_order_goes_after_its_default_predecessor()
    {
        var order = NavigationLayout.Arrange(["log", "start", "activities", "workspaces", "ssh", "actions", "networks", "tunnels", "all"]);

        Assert.Equal(["log", "start", "activities", "workspaces", "rdp", "ssh", "actions", "networks", "tunnels", "all"], order);
        Assert.Equal("start", NavigationLayout.Arrange(["log"])[0]);
    }

    [Fact]
    public void Hidden_pages_are_left_out_but_the_start_page_never_is()
    {
        var visible = NavigationLayout.Visible(null, ["start", "networks", "tunnels", "all"]);

        Assert.Equal(["start", "activities", "workspaces", "rdp", "ssh", "actions", "log"], visible);
    }

    [Fact]
    public void Moving_skips_over_hidden_pages_which_keep_their_place()
    {
        string[] hidden = ["networks", "tunnels", "all"];

        var order = NavigationLayout.Move(null, hidden, "log", -1);

        Assert.Equal(["start", "activities", "workspaces", "rdp", "ssh", "log", "actions", "networks", "tunnels", "all"], order);
        Assert.Equal(NavigationLayout.DefaultOrder, NavigationLayout.Move(null, hidden, "start", -1));
        Assert.Equal(NavigationLayout.DefaultOrder, NavigationLayout.Move(null, hidden, "log", +1));
    }

    [Fact]
    public void Hiding_and_showing()
    {
        var hidden = NavigationLayout.SetHidden(null, "networks", hide: true);
        Assert.Equal(["networks"], hidden);
        Assert.Equal(["networks"], NavigationLayout.SetHidden(hidden, "start", hide: true));
        Assert.Null(NavigationLayout.SetHidden(hidden, "networks", hide: false));
    }
}
