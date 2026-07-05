using Microsoft.Maui.Controls;
using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class ProfilePage : ContentView
{
    public ProfilePage(ProfileViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
