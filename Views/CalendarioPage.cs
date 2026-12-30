using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using PegadaMVM.Controls;
using PegadaMVM.Services;

namespace PegadaMVM.Views;

/// <summary>Calendario aberto junto ao campo tocado. Escolher um dia, ou tocar fora, fecha.</summary>
public class CalendarioPage : ContentPage
{
	private const double Folga = 8;

	private readonly View _ancora;
	private readonly Border _quadro;
	private bool _fechando;

	private CalendarioPage(View ancora, DateTime? data, DateTime? minima, Action<DateTime> aoEscolher)
	{
		_ancora = ancora;
		BackgroundColor = Color.FromArgb("#26000000");
		On<Microsoft.Maui.Controls.PlatformConfiguration.iOS>().SetModalPresentationStyle(UIModalPresentationStyle.OverFullScreen);

		var calendario = new CalendarioView
		{
			Data = data,
			Minima = minima,
			EscolherCommand = new AsyncRelayCommand<DateTime>(async dia =>
			{
				await FecharAsync();
				aoEscolher(dia);
			}),
		};
		calendario.Abrir();

		_quadro = new Border
		{
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
			Padding = 10,
			HorizontalOptions = LayoutOptions.Start,
			VerticalOptions = LayoutOptions.Start,
			Content = calendario,
		};

		var fundo = new BoxView { Color = Colors.Transparent };
		var toque = new TapGestureRecognizer();
		toque.Tapped += async (_, _) => await FecharAsync();
		fundo.GestureRecognizers.Add(toque);
		Content = new Grid { IgnoreSafeArea = true, Children = { fundo, _quadro } };
		_quadro.SizeChanged += (_, _) => Ancorar();
	}

	/// <summary>Sem data marcada, abre no mes da minima ou no atual.</summary>
	public static Task AbrirAsync(View ancora, DateTime? data, DateTime? minima, Action<DateTime> aoEscolher) =>
		Dialogo.AbrirModalAsync(new CalendarioPage(ancora, data, minima, aoEscolher));

	/// <summary>Embaixo do campo ou, sem espaco, em cima.</summary>
	private void Ancorar()
	{
		if (_quadro.Width <= 0 || Height <= 0)
			return;

		var campo = SeletorOpcoesView.PosicaoNaTela(_ancora);
		var x = campo.X + (_ancora.Width - _quadro.Width) / 2;
		var abaixo = campo.Y + _ancora.Height + Folga;
		var y = abaixo + _quadro.Height + Folga <= Height ? abaixo : campo.Y - _quadro.Height - Folga;
		_quadro.TranslationX = Math.Clamp(x, Folga, Math.Max(Folga, Width - _quadro.Width - Folga));
		_quadro.TranslationY = Math.Max(Folga, y);
	}

	private async Task FecharAsync()
	{
		if (_fechando)
			return;

		_fechando = true;
		await Dialogo.FecharModalAsync();
	}
}
