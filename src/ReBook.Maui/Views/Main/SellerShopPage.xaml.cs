using ReBook.Maui.ViewModels.Main;
using ReBook.Shared;

namespace ReBook.Maui.Views.Main;

public partial class SellerShopPage : ContentPage
{
    private readonly SellerShopViewModel _viewModel;

    public SellerShopPage(SellerShopViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _viewModel = viewModel;
    }

    private async void OnBookSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Book book)
        {
            await _viewModel.GoToBookDetailCommand.ExecuteAsync(book);
            ((CollectionView)sender).SelectedItem = null;
        }
    }
}
