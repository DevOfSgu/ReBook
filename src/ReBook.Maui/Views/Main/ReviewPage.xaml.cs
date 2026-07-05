using ReBook.Maui.ViewModels.Main;

namespace ReBook.Maui.Views.Main;

public partial class ReviewPage : ContentPage
{
    private readonly ReviewViewModel _viewModel;

    public ReviewPage(ReviewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        UpdateStarIcons();
    }

    private void SetRating(int value)
    {
        _viewModel.Rating = value;
        UpdateStarIcons();
    }

    private void UpdateStarIcons()
    {
        var stars = new[] { Star1, Star2, Star3, Star4, Star5 };
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].Text = i < _viewModel.Rating ? "★" : "☆";
        }
    }

    private void OnStar1Tapped(object? sender, TappedEventArgs e) => SetRating(1);
    private void OnStar2Tapped(object? sender, TappedEventArgs e) => SetRating(2);
    private void OnStar3Tapped(object? sender, TappedEventArgs e) => SetRating(3);
    private void OnStar4Tapped(object? sender, TappedEventArgs e) => SetRating(4);
    private void OnStar5Tapped(object? sender, TappedEventArgs e) => SetRating(5);
}
