#nullable enable

using System;
using System.Windows.Controls;
using FocusForge.App.Models;

namespace FocusForge.App.Views;

public partial class WorkoutView : System.Windows.Controls.UserControl
{
    public WorkoutView()
    {
        InitializeComponent();
        WorkoutTypeCombo.ItemsSource = Enum.GetValues(typeof(WorkoutType));
    }
}
