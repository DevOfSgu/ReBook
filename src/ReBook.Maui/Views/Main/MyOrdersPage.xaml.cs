using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class MyOrdersPage : ContentPage
{
    public MyOrdersPage(MyOrdersViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is MyOrdersViewModel vm)
        {
            await vm.LoadDataAsync();
        }
    }
}
