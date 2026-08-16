using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using NammaKalugumalai.Mobile.Services;
using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Mobile.ViewModels;

public class FeedViewModel : INotifyPropertyChanged
{
    private readonly PostApiService _apiService;
    private bool _isLoading;
    private const string MerchantUpi = "lakshmanapandian777-1@oksbi";
    private const string MerchantPhone = "919345867601";

    public ObservableCollection<PostDto> FeedPosts { get; } = new();

    public bool IsLoading
    {
        get => _isLoading;
        set { _isLoading = value; OnPropertyChanged(); }
    }

    public ICommand RefreshFeedCommand { get; }
    public ICommand LikePostCommand { get; }
    public ICommand SharePostCommand { get; }
    public ICommand DirectUpiCommand { get; }
    public ICommand WhatsAppOrderCommand { get; }

    public FeedViewModel(PostApiService apiService)
    {
        _apiService = apiService;
        RefreshFeedCommand = new Command(async () => await LoadFeedAsync());
        LikePostCommand = new Command<PostDto>(OnLikePost);
        SharePostCommand = new Command<PostDto>(OnSharePost);
        DirectUpiCommand = new Command<TaggedItemDto>(OnDirectUpi);
        WhatsAppOrderCommand = new Command<TaggedItemDto>(OnWhatsAppOrder);
    }

    public async Task LoadFeedAsync()
    {
        if (IsLoading) return;

        IsLoading = true;
        try
        {
            var posts = await _apiService.GetFeedPostsAsync();
            var baseUrl = PostApiService.ApiBaseUrl.TrimEnd('/');

            FeedPosts.Clear();
            if (posts != null && posts.Count > 0)
            {
                foreach (var post in posts)
                {
                    // Ensure relative media URLs resolve to absolute endpoints
                    if (!string.IsNullOrWhiteSpace(post.MediaUrl) && !post.MediaUrl.StartsWith("http"))
                    {
                        var cleanRelPath = post.MediaUrl.StartsWith("/") ? post.MediaUrl : "/" + post.MediaUrl;
                        post.MediaUrl = $"{baseUrl}{cleanRelPath}";
                    }
                    FeedPosts.Add(post);
                }
            }
            else
            {
                // Fallback sample item if database has no posts
                FeedPosts.Add(new PostDto
                {
                    Id = "demo-1",
                    Title = "Men Blue Handloom Shirt",
                    TitleTamil = "ஆண்கள் நீல நிற பாரம்பரிய சட்டை",
                    Category = "Men Fashion",
                    MediaUrl = "https://images.unsplash.com/photo-1602810318383-e386cc2a3ccf?w=600",
                    CreatedAt = DateTime.UtcNow,
                    Items = new List<TaggedItemDto>
                    {
                        new()
                        {
                            Name = "Men Blue Shirt",
                            NameTamil = "நீல நிற சட்டை",
                            Price = 300,
                            OriginalPrice = 450,
                            Sizes = new List<string> { "S", "M", "L", "XL" }
                        }
                    }
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[FeedViewModel Error]: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void OnLikePost(PostDto post)
    {
        if (post == null) return;
        Application.Current?.MainPage?.DisplayAlert("❤️ Liked!", $"You liked: {post.Title}", "OK");
    }

    private async void OnSharePost(PostDto post)
    {
        if (post == null) return;
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = post.Title,
            Text = $"{post.Title} ({post.TitleTamil})\nCheck this out on Namma Kalugumalai App!\n{post.MediaUrl}"
        });
    }

    private async void OnDirectUpi(TaggedItemDto item)
    {
        if (item == null) return;
        var note = Uri.EscapeDataString($"Namma Kalugumalai - {item.Name}");
        var upiUri = $"upi://pay?pa={MerchantUpi}&pn=Namma%20Kalugumalai&am={item.Price}&tn={note}&cu=INR";
        
        try
        {
            await Launcher.OpenAsync(new Uri(upiUri));
        }
        catch
        {
            await Application.Current?.MainPage?.DisplayAlert("UPI App Required", $"Could not launch UPI directly. Pay {item.Price} to UPI ID: {MerchantUpi}", "OK")!;
        }
    }

    private async void OnWhatsAppOrder(TaggedItemDto item)
    {
        if (item == null) return;
        var message = Uri.EscapeDataString($"வணக்கம்! நான் நம்ம கழுகுமலை செயலியில் இருந்து ஆர்டர் செய்ய விரும்புகிறேன்:\n\n🛍️ *பொருள்:* {item.Name} ({item.NameTamil})\n💰 *விலை:* {item.Price}");
        var waUrl = $"https://wa.me/{MerchantPhone}?text={message}";
        await Launcher.OpenAsync(new Uri(waUrl));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}