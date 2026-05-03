#nullable enable

using System;
using System.Windows.Controls;
using FocusForge.App.Models;
using FocusForge.App.ViewModels;

namespace FocusForge.App.Views;

public partial class SettingsView : System.Windows.Controls.UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        ThemeCombo.ItemsSource = Enum.GetValues(typeof(ThemeMode));
    }

    private void WebhookSecretBox_OnPasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            vm.WebhookSecret = WebhookSecretBox.Password;
        }
    }
}
