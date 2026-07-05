using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using ReBook.Maui.Services;
using ReBook.Shared;
using System.Collections.ObjectModel;

namespace ReBook.Maui.ViewModels.Main;

public partial class MainContainerViewModel : ObservableObject
{
    private readonly ApiService _apiService;

    public MainContainerViewModel(ApiService apiService)
    {
        _apiService = apiService;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHomeSelected))]
    [NotifyPropertyChangedFor(nameof(IsSearchSelected))]
    [NotifyPropertyChangedFor(nameof(IsSellSelected))]
    [NotifyPropertyChangedFor(nameof(IsCartSelected))]
    [NotifyPropertyChangedFor(nameof(IsProfileSelected))]
    private int _currentTabIndex = 0;

    public bool IsHomeSelected => CurrentTabIndex == 0;
    public bool IsSearchSelected => CurrentTabIndex == 1;
    public bool IsSellSelected => CurrentTabIndex == 2;
    public bool IsCartSelected => CurrentTabIndex == 3;
    public bool IsProfileSelected => CurrentTabIndex == 4;

    [RelayCommand]
    private async Task SwitchTab(string indexStr)
    {
        try
        {
            if (int.TryParse(indexStr, out int index))
            {
                // Kiểm tra tài khoản còn hoạt động không mỗi lần chuyển tab
                var isActive = await _apiService.CheckAccountActiveAsync();
                if (!isActive)
                {
                    if (Application.Current is App app)
                        app.SwitchToLoginPage();
                    return;
                }

                var previousTabIndex = CurrentTabIndex;
                CurrentTabIndex = index;

                // Nếu rời khỏi tab đăng tin (index 2) -> gửi tin nhắn để clear form
                if (previousTabIndex == 2 && index != 2)
                {
                    CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger.Default.Send(new ClearAddBookFormMessage());
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] SwitchTab: {ex.Message}");
        }
    }

    // --- Chatbot state ---
    [ObservableProperty]
    private bool _isChatVisible;

    [ObservableProperty]
    private ObservableCollection<ChatMessageViewModel> _chatMessages = new();

    [ObservableProperty]
    private string _chatInput = string.Empty;

    [ObservableProperty]
    private bool _isChatSending;

    [RelayCommand]
    private void ToggleChat()
    {
        IsChatVisible = !IsChatVisible;
        if (IsChatVisible && ChatMessages.Count == 0)
        {
            ChatMessages.Add(new ChatMessageViewModel
            {
                Text = "👋 Xin chào! Tôi là trợ lý ảo của ReBook. Tôi có thể hỗ trợ bạn về:\n• Đơn hàng & vận chuyển\n• Tài khoản & đăng bán\n• Thanh toán & hoàn tiền\n• Các vấn đề khác liên quan đến ứng dụng\n\nBạn cần tôi giúp gì ạ?",
                IsUser = false
            });
        }
    }

    [RelayCommand]
    private async Task SendChat()
    {
        var text = ChatInput?.Trim();
        if (string.IsNullOrEmpty(text)) return;

        ChatInput = string.Empty;

        ChatMessages.Add(new ChatMessageViewModel
        {
            Text = text,
            IsUser = true
        });

        IsChatSending = true;
        try
        {
            var history = new List<ChatMessageDto>();
            foreach (var msg in ChatMessages.SkipLast(1))
            {
                history.Add(new ChatMessageDto
                {
                    Role = msg.IsUser ? "user" : "model",
                    Parts = msg.Text
                });
            }

            if (history.Count > 20)
                history = history.Skip(history.Count - 20).ToList();

            var reply = await _apiService.ChatAsync(text, history);

            ChatMessages.Add(new ChatMessageViewModel
            {
                Text = reply ?? "Xin lỗi, tôi không thể kết nối đến máy chủ. Vui lòng thử lại sau.",
                IsUser = false
            });
        }
        catch
        {
            ChatMessages.Add(new ChatMessageViewModel
            {
                Text = "Đã có lỗi xảy ra. Vui lòng thử lại.",
                IsUser = false
            });
        }
        finally
        {
            IsChatSending = false;
        }
    }
}
