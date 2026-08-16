using NammaKalugumalai.Shared;

namespace NammaKalugumalai.Mobile.Views;

public partial class ProductDetailPopup : ContentPage
{
    private readonly TaggedItemDto _item;
    private const string MerchantUpi = "lakshmanapandian777-1@oksbi";
    private const string MerchantPhone = "919345867601";

    public ProductDetailPopup(TaggedItemDto item, string mediaUrl = "")
    {
        InitializeComponent();
        _item = item;

        ProductNameLabel.Text = item.Name;
        ProductNameTamilLabel.Text = item.NameTamil;
        PriceLabel.Text = $"{item.Price}";
        OriginalPriceLabel.Text = item.OriginalPrice > 0 ? $"{item.OriginalPrice}" : "";
        SizesLabel.Text = item.Sizes != null && item.Sizes.Any() ? $"Available Sizes: {string.Join(", ", item.Sizes)}" : "";
        ProductImage.Source = !string.IsNullOrEmpty(mediaUrl) ? mediaUrl : "https://via.placeholder.com/400x300";
    }

    private async void OnCloseClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();

    private async void OnBuyNowClicked(object sender, EventArgs e)
    {
        var note = Uri.EscapeDataString($"Namma Kalugumalai - {_item.Name}");
        var upiUri = $"upi://pay?pa={MerchantUpi}&pn=Namma%20Kalugumalai&am={_item.Price}&tn={note}&cu=INR";
        try
        {
            await Launcher.OpenAsync(new Uri(upiUri));
        }
        catch
        {
            await DisplayAlert("UPI App", $"UPI ID: {MerchantUpi}", "OK");
        }
    }

    private async void OnWhatsAppClicked(object sender, EventArgs e)
    {
        var msg = Uri.EscapeDataString($"வணக்கம்! நான் {_item.Name} ({_item.Price}) ஆர்டர் செய்ய விரும்புகிறேன்.");
        var url = $"https://wa.me/{MerchantPhone}?text={msg}";
        await Launcher.OpenAsync(new Uri(url));
    }
}