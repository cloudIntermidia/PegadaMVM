using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using Microsoft.Maui.Controls.Shapes;
using PegadaMVM.Services;
using iOSPlataforma = Microsoft.Maui.Controls.PlatformConfiguration.iOS;
using ScrollView = Microsoft.Maui.Controls.ScrollView;

namespace PegadaMVM.Views;

/// <summary>Aviso com o texto rolavel (MensagemRolavelPopup do PegadaMV); so o OK fecha. Abrir por Dialogo.AvisarLongoAsync.</summary>
public class MensagemRolavelPage : ContentPage
{
	private const double LarguraMaxima = 400;

	private readonly TaskCompletionSource _fechada = new();
	private readonly ScrollView _rolagem;
	private readonly Border _caixa;

	public MensagemRolavelPage(string titulo, string mensagem)
	{
		On<iOSPlataforma>().SetModalPresentationStyle(UIModalPresentationStyle.OverFullScreen);
		BackgroundColor = Color.FromArgb("#66000000");

		var ok = new Button
		{
			Text = "OK",
			TextColor = Color.FromArgb("#007AFF"),
			BackgroundColor = Colors.Transparent,
			FontSize = 17,
			FontAttributes = FontAttributes.Bold,
			HeightRequest = 50,
		};
		ok.Clicked += async (_, _) =>
		{
			ok.IsEnabled = false;
			await Dialogo.FecharModalAsync();
			_fechada.TrySetResult();
		};

		_rolagem = new ScrollView
		{
			Padding = new Thickness(20, 0),
			Content = new Label { Text = mensagem, FontSize = 15, TextColor = Colors.Black, HorizontalTextAlignment = TextAlignment.Center },
		};
		_caixa = new Border
		{
			BackgroundColor = Color.FromArgb("#F2F2F2"),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 14 },
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			WidthRequest = LarguraMaxima,
			Content = new VerticalStackLayout
			{
				Children =
				{
					new Label { Text = titulo, FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Colors.Black, HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(20, 20, 20, 8) },
					_rolagem,
					new BoxView { Color = Color.FromArgb("#C8C8C8"), HeightRequest = 0.5, Margin = new Thickness(0, 18, 0, 0) },
					ok,
				},
			},
		};
		Content = new Grid { _caixa };
	}

	/// <summary>Termina quando o usuario toca em OK.</summary>
	public Task Fechada => _fechada.Task;

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		if (width <= 0 || height <= 0)
			return;

		_caixa.WidthRequest = Math.Min(LarguraMaxima, width - 40);
		_rolagem.MaximumHeightRequest = height * 0.65;
	}

	protected override bool OnBackButtonPressed() => true;
}
