using System.Windows;
using Wpf.Ui.Controls;

namespace Shred.Wpf;

/// <summary>
/// Base window for Shred so the WPF-UI FluentWindow base type resolves cleanly
/// from the Shred.Wpf namespace.
/// </summary>
public class ShredFluentWindow : global::Wpf.Ui.Controls.FluentWindow
{
    /// <summary>
    /// Applies the WPF-UI resources and Mica fallback needed by windows created
    /// outside the normal <see cref="App"/> startup path (for example in tests).
    /// </summary>
    protected void InitializeFluentShell()
    {
        if (Application.Current is null)
        {
            Resources.MergedDictionaries.Add(new global::Wpf.Ui.Markup.ThemesDictionary());
            Resources.MergedDictionaries.Add(new global::Wpf.Ui.Markup.ControlsDictionary());
        }

        if (!WindowBackdrop.IsSupported(WindowBackdropType.Mica))
        {
            WindowBackdropType = WindowBackdropType.None;
        }
    }
}
