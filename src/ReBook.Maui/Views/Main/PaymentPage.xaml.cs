using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class PaymentPage : ContentPage
{
    private readonly PaymentViewModel _viewModel;

    public PaymentPage(PaymentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _viewModel = viewModel;
    }

    private void OnCodTapped(object? sender, TappedEventArgs e)
    {
        _viewModel.SelectPaymentMethod("cod");
    }

    private void OnBankTransferTapped(object? sender, TappedEventArgs e)
    {
        _viewModel.SelectPaymentMethod("bank");
    }
}
