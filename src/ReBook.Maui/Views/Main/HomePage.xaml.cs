using ReBook.Maui.ViewModels.Main;
using ReBook.Shared;

namespace ReBook.Maui.Views.Main;

public partial class HomePage : ContentView
{
    private readonly HomeViewModel _viewModel;

    public HomePage(HomeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _viewModel = viewModel;
    }

    private async void OnBookSelected(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (e.CurrentSelection.FirstOrDefault() is Book book)
            {
                ((CollectionView)sender).SelectedItem = null;
                _viewModel.GoToBookDetailCommand.Execute(book);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] HomePage.OnBookSelected: {ex.Message}\n{ex.StackTrace}");
        }
    }
}
