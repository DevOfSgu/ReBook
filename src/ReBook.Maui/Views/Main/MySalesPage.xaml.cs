using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class MySalesPage : ContentPage
{
    public MySalesPage(MySalesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is MySalesViewModel vm)
        {
            vm.LoadDataCommand.Execute(null);
        }
    }
}
