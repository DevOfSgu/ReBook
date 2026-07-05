using Microsoft.Maui.Controls;
using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class AddBookPage : ContentView
{
    public AddBookPage(AddBookViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
