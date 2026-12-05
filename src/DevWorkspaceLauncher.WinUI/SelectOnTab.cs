using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// Tabbing into a text field selects its text, so typing replaces the value, in every window and
/// dialog of the app (also the text part of combo-like boxes such as AutoSuggestBox and NumberBox).
/// A click still just places the caret.
/// </summary>
internal static class SelectOnTab
{
    public static void Attach() => FocusManager.GotFocus += (_, args) =>
    {
        switch (args.NewFocusedElement)
        {
            case TextBox { FocusState: FocusState.Keyboard } text:
                text.SelectAll();
                break;

            case PasswordBox { FocusState: FocusState.Keyboard } password:
                password.SelectAll();
                break;
        }
    };
}
