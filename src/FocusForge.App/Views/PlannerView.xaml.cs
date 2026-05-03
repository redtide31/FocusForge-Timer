#nullable enable

using System;
using System.Windows.Controls;
using FocusForge.App.Models;

namespace FocusForge.App.Views;

public partial class PlannerView : System.Windows.Controls.UserControl
{
    public PlannerView()
    {
        InitializeComponent();
        CategoryCombo.ItemsSource = Enum.GetValues(typeof(TimeBlockCategory));
    }
}
