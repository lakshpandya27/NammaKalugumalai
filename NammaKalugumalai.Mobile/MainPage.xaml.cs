using NammaKalugumalai.Mobile.ViewModels;

namespace NammaKalugumalai.Mobile;

public partial class MainPage : ContentPage
{
    private readonly FeedViewModel _vm;

    public MainPage(FeedViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadFeedAsync();
    }
}