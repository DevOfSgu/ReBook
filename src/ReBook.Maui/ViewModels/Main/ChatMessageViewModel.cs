using CommunityToolkit.Mvvm.ComponentModel;

namespace ReBook.Maui.ViewModels.Main;

public partial class ChatMessageViewModel : ObservableObject
{
    public string Text { get; set; } = string.Empty;
    public bool IsUser { get; set; }
    public bool IsBot => !IsUser;
    public string BubbleColor => IsUser ? "#0D6B8C" : "#F0F0F0";
    public string TextColor => IsUser ? "White" : "#212121";
}
