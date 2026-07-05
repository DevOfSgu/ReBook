using Microsoft.Maui.Controls;
using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class EditProfilePage : ContentPage
{
    public EditProfilePage(EditProfileViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
