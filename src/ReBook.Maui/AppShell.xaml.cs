using Microsoft.Extensions.DependencyInjection;
using ReBook.Maui.Views.Main;

namespace ReBook.Maui;

public partial class AppShell : Shell
{
	public AppShell(MainContainerPage mainContainerPage)
	{
		InitializeComponent();

		// Gán page đã được DI inject vào ShellContent thay vì dùng DataTemplate
		// (DataTemplate sẽ tạo page bằng new() không qua DI → crash)
		if (MainShellContent != null)
		{
			MainShellContent.Content = mainContainerPage;
		}

		Routing.RegisterRoute(nameof(Views.Auth.RegisterPage), typeof(Views.Auth.RegisterPage));
		Routing.RegisterRoute(nameof(Views.Auth.OtpVerificationPage), typeof(Views.Auth.OtpVerificationPage));
		Routing.RegisterRoute(nameof(Views.Auth.ForgotPasswordPage), typeof(Views.Auth.ForgotPasswordPage));
		Routing.RegisterRoute(nameof(Views.Main.HomePage), typeof(Views.Main.HomePage));
		Routing.RegisterRoute(nameof(Views.Main.EditProfilePage), typeof(Views.Main.EditProfilePage));
		Routing.RegisterRoute(nameof(Views.Main.BookDetailPage), typeof(Views.Main.BookDetailPage));
		Routing.RegisterRoute(nameof(Views.Main.SellerShopPage), typeof(Views.Main.SellerShopPage));
		Routing.RegisterRoute(nameof(Views.Main.PaymentPage), typeof(Views.Main.PaymentPage));
		Routing.RegisterRoute(nameof(Views.Main.MyOrdersPage), typeof(Views.Main.MyOrdersPage));
		Routing.RegisterRoute(nameof(Views.Main.MySalesPage), typeof(Views.Main.MySalesPage));
		Routing.RegisterRoute(nameof(Views.Main.ReviewPage), typeof(Views.Main.ReviewPage));
	}
}
