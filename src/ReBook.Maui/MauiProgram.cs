using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using ReBook.Maui.ViewModels;
using ReBook.Maui.Views;
using ReBook.Maui.Views.Auth;
using ReBook.Maui.ViewModels.Auth;
using ReBook.Maui.ViewModels.Main;
using ReBook.Maui.Views.Main;
using ReBook.Maui.Services;

namespace ReBook.Maui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				fonts.AddFont("Inter-Regular.ttf", "InterRegular");
				fonts.AddFont("Inter-Medium.ttf", "InterMedium");
				fonts.AddFont("Inter-SemiBold.ttf", "InterSemiBold");
				fonts.AddFont("Inter-Bold.ttf", "InterBold");
				fonts.AddFont("MaterialSymbolsOutlined.ttf", "MaterialSymbols");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		// Tích hợp ApiService trỏ về ngrok backend
		builder.Services.AddSingleton(sp => 
		{
			var client = new HttpClient { BaseAddress = new Uri("https://nonstereotyped-biometrical-amir.ngrok-free.dev") };
			client.DefaultRequestHeaders.Add("ngrok-skip-browser-warning", "true");
			return client;
		});
		builder.Services.AddSingleton<ApiService>();
		builder.Services.AddSingleton<CartService>();

		// ViewModels
		builder.Services.AddTransient<LoginViewModel>();
		builder.Services.AddTransient<RegisterViewModel>();
		builder.Services.AddTransient<OtpVerificationViewModel>();
		builder.Services.AddTransient<ForgotPasswordViewModel>();
		builder.Services.AddTransient<PaymentViewModel>();
		builder.Services.AddTransient<MyOrdersViewModel>();
		builder.Services.AddTransient<MySalesViewModel>();
		builder.Services.AddTransient<ReviewViewModel>();
		
		builder.Services.AddSingleton<HomeViewModel>();
		builder.Services.AddSingleton<SearchViewModel>();
		builder.Services.AddSingleton<MainContainerViewModel>();
		builder.Services.AddSingleton<ProfileViewModel>();
		builder.Services.AddSingleton<AddBookViewModel>();
		builder.Services.AddSingleton<CartViewModel>();
		
		builder.Services.AddTransient<EditProfileViewModel>();
		builder.Services.AddTransient<BookDetailViewModel>();
		builder.Services.AddTransient<SellerShopViewModel>();

		// Views
		builder.Services.AddTransient<LoginPage>();
		builder.Services.AddTransient<RegisterPage>();
		builder.Services.AddTransient<OtpVerificationPage>();
		builder.Services.AddTransient<ForgotPasswordPage>();
		
		builder.Services.AddTransient<AppShell>();
		builder.Services.AddSingleton<HomePage>();
		builder.Services.AddSingleton<SearchPage>();
		builder.Services.AddSingleton<MainContainerPage>();
		builder.Services.AddSingleton<ProfilePage>();
		builder.Services.AddSingleton<AddBookPage>();
		builder.Services.AddSingleton<CartPage>();
		
		builder.Services.AddTransient<EditProfilePage>();
		builder.Services.AddTransient<BookDetailPage>();
		builder.Services.AddTransient<SellerShopPage>();
		builder.Services.AddTransient<PaymentPage>();
		builder.Services.AddTransient<MyOrdersPage>();
		builder.Services.AddTransient<MySalesPage>();
		builder.Services.AddTransient<ReviewPage>();

		return builder.Build();
	}
}
