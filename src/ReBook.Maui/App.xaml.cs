using Microsoft.Extensions.DependencyInjection;
using ReBook.Maui.Views.Auth;
using ReBook.Maui.Views.Main;

namespace ReBook.Maui;

public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    public App(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] AppDomain Unhandled Exception: {args.ExceptionObject}");
        };
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var loginPage = _serviceProvider.GetRequiredService<LoginPage>();
        var navigationPage = new NavigationPage(loginPage)
        {
            BarBackgroundColor = Colors.White,
            BarTextColor = Colors.Black
        };
        return new Window(navigationPage);
    }

    /// <summary>
    /// Call this after successful login to swap from LoginPage to AppShell (MainContainerPage).
    /// </summary>
    public void SwitchToMainShell()
    {
        if (Windows.Count > 0)
        {
            // Resolve AppShell qua DI để các trang con (BookDetailPage, EditProfilePage…)
            // được inject đúng dependencies thay vì crash khi navigate
            var shell = _serviceProvider.GetRequiredService<AppShell>();
            Windows[0].Page = shell;
        }
    }

    /// <summary>
    /// Call when user is locked/logged out to swap back to LoginPage.
    /// </summary>
    public void SwitchToLoginPage()
    {
        if (Windows.Count > 0)
        {
            var loginPage = _serviceProvider.GetRequiredService<LoginPage>();
            var navigationPage = new NavigationPage(loginPage)
            {
                BarBackgroundColor = Colors.White,
                BarTextColor = Colors.Black
            };
            Windows[0].Page = navigationPage;
        }
    }
}