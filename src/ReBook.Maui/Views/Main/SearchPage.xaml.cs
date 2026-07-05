using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class SearchPage : ContentView
{
    public SearchPage(SearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
