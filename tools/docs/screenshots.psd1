# Every screenshot and screen recording in docs/user, and how to get to it in the app.
# tools/docs/Update-Screenshots.ps1 takes them all in a clean Windows (the screenshot VM or Windows Sandbox), with the fictional demo data in
# docs/user/demo. To add one: add an entry here, run the script (-Only <name> for just that one), and
# reference docs/user/images/<name>.png (or .gif for a recording) from the page.
#
# A shot:
#   Name     file name in docs/user/images, without extension
#   Page     the tab to open first, by its name in the navigation rail
#   Steps    what to do before capturing, in order (see below)
#   After    steps that tidy up afterwards, such as closing a dialog with {ESC}; run even on failure
#   Window   capture another window of the app instead of the main one, by title (wildcards allowed)
#   Element  capture only this element (by its automation name), with a small margin around it
#   Record   $true: a screen recording of the steps instead of a screenshot (docs/user/images/<name>.gif).
#            Use sparingly: only where the movement explains something a still image cannot.
#
# A step is one of:
#   @{ Page = 'Actions' }             open a tab
#   @{ Click = 'Edit' }               invoke a button (or any element) by its name
#   @{ Select = 'Build server' }      select the list row that shows this text
#   @{ MouseClick = 'Contoso lab' }   a real left click on the element; RightClick, DoubleClick too
#   @{ Type = 'team' }                set the Search box (Into = '<box name>' for another one);
#                                     Slowly = $true types it one character at a time, for recordings
#   @{ Key = '{ESC}' }                SendKeys syntax
#   @{ Wait = 1500 }                  milliseconds; any step can also carry Wait (default 400)
#   In = 'title*'                     on any step: look for the element in that window, not the main one
@{
    # The main window's size in pixels at 100% scaling. Toolbars wrap: at this width the longest ones
    # (Actions, RDP sessions, SSH hosts) take two lines.
    WindowSize = @{ Width = 1400; Height = 780 }

    Shots      = @(
        @{ Name = 'start-page'; Page = 'Start' }
        @{ Name = 'all-items'; Page = 'All items' }
        @{ Name = 'activities'; Page = 'Activities' }
        @{
            Name  = 'activity-editor'; Page = 'Activities'
            Steps = @(@{ Select = 'Release night' }, @{ Click = 'Edit'; Wait = 1000 })
            After = @(@{ Key = '{ESC}' })
        }
        @{ Name = 'actions'; Page = 'Actions' }
        @{
            Name  = 'actions-filter'; Page = 'Actions'
            # A column in the middle: the menu of the last column opens past the window's edge.
            Steps = @(@{ Click = 'Filter on kind.'; Wait = 800 })
            After = @(@{ Key = '{ESC}' })
        }
        @{ Name = 'vscode-workspaces'; Page = 'VS Code workspaces'; Steps = @(@{ MouseClick = 'Show all recent'; Wait = 1000 }) }   # a mouse click: no focus tooltip
        @{ Name = 'rdp-sessions'; Page = 'RDP sessions' }
        @{
            Name  = 'rdp-session-editor'; Page = 'RDP sessions'
            Steps = @(@{ Select = 'Build server' }, @{ Click = 'Edit'; Wait = 1000 })
            After = @(@{ Key = '{ESC}' })
        }
        @{ Name = 'ssh-hosts'; Page = 'SSH hosts' }
        @{ Name = 'networks'; Page = 'Networks' }
        @{
            Name   = 'network-details'; Page = 'Networks'
            Steps  = @(@{ DoubleClick = 'Contoso lab'; Wait = 1500 })
            Window = 'Contoso lab - network'
            After  = @(@{ Key = '%{F4}'; In = 'Contoso lab - network' })
        }
        @{ Name = 'activity-log'; Page = 'Activity log' }
        @{ Name = 'settings'; Page = 'Settings' }

        # Recordings
        @{
            Name   = 'search-and-filter'; Page = 'Actions'; Record = $true
            Steps  = @(
                @{ Type = 'contoso'; Slowly = $true; Wait = 1200 }
                @{ Type = ''; Wait = 600 }
                @{ MouseClick = 'Filter on Stops by.'; Wait = 900 }
                @{ MouseClick = 'Process'; Wait = 1500 }
                @{ MouseClick = 'Showing only Stops by Process. Click to change.'; Wait = 900 }
                @{ MouseClick = 'All'; Wait = 1000 }
            )
            After  = @(@{ Type = '' })
        }
    )
}
