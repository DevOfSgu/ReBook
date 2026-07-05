using ReBook.Maui.ViewModels.Auth;

namespace ReBook.Maui.Views.Auth;

public partial class OtpVerificationPage : ContentPage
{
    public OtpVerificationPage(OtpVerificationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var entry = sender as Entry;
        if (entry == null) return;

        if (!string.IsNullOrEmpty(e.NewTextValue))
        {
            // Tự động chuyển sang ô tiếp theo khi nhập số
            if (entry == Entry1) Entry2.Focus();
            else if (entry == Entry2) Entry3.Focus();
            else if (entry == Entry3) Entry4.Focus();
            else if (entry == Entry4) Entry5.Focus();
            else if (entry == Entry5) Entry6.Focus();
            else if (entry == Entry6) entry.Unfocus();
        }
        else
        {
            // Quay về ô trước khi xoá
            if (entry == Entry6) Entry5.Focus();
            else if (entry == Entry5) Entry4.Focus();
            else if (entry == Entry4) Entry3.Focus();
            else if (entry == Entry3) Entry2.Focus();
            else if (entry == Entry2) Entry1.Focus();
        }
    }
}
