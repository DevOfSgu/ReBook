using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class CartPage : ContentView
{
    public CartPage(CartViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}