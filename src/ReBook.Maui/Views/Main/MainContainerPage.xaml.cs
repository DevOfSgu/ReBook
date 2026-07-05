using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class MainContainerPage : ContentPage
{
    private readonly HomePage _homePage;
    private readonly SearchPage _searchPage;
    private readonly ProfilePage _profilePage;
    private readonly AddBookPage _addBookPage;
    private readonly CartPage _cartPage;

    public MainContainerPage(MainContainerViewModel viewModel, HomePage homePage, SearchPage searchPage, ProfilePage profilePage, AddBookPage addBookPage, CartPage cartPage)
    {
        try
        {
            InitializeComponent();
            BindingContext = viewModel;
            _homePage = homePage;
            _searchPage = searchPage;
            _profilePage = profilePage;
            _addBookPage = addBookPage;
            _cartPage = cartPage;

            // Set the content of the home tab dynamically from HomePage's content
            if (homePage != null)
            {
                HomeContentContainer.Content = homePage;
            }

            // Set the content of the search tab dynamically from SearchPage's content
            if (searchPage != null)
            {
                SearchContentContainer.Content = searchPage;
            }

            // Set the content of the profile tab dynamically from ProfilePage's content
            if (profilePage != null)
            {
                ProfileContentContainer.Content = profilePage;
            }

            // Set the content of the sell tab dynamically from AddBookPage's content
            if (addBookPage != null)
            {
                SellContentContainer.Content = addBookPage;
            }

            // Set the content of the cart tab dynamically from CartPage's content
            if (cartPage != null)
            {
                CartContentContainer.Content = cartPage;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] MainContainerPage constructor: {ex.Message}\n{ex.StackTrace}");
        }
    }

    protected override void OnAppearing()
    {
        try
        {
            base.OnAppearing();
            
            // Trigger data load for the home view when the container appears
            if (_homePage?.BindingContext is HomeViewModel homeVm)
            {
                homeVm.LoadDataCommand.Execute(null);
            }

            // Trigger data load for the profile view when the container appears
            if (_profilePage?.BindingContext is ProfileViewModel profileVm)
            {
                profileVm.LoadDataCommand.Execute(null);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] MainContainerPage.OnAppearing: {ex.Message}\n{ex.StackTrace}");
        }
    }
}
