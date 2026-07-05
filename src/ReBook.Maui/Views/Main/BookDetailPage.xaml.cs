using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class BookDetailPage : ContentPage
{
    public BookDetailPage(BookDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
