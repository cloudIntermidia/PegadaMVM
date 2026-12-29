using PegadaMVM.Models;

namespace PegadaMVM.Controls;

/// <summary>Aviso de "aguarde" por cima da tela, que tambem segura os toques. BindingContext e o IndicadorEspera.</summary>
public class EsperaView : ContentView
{
	public EsperaView()
	{
		SetBinding(IsVisibleProperty, new Binding(nameof(IndicadorEspera.Visivel)));

		var mensagem = new Label { TextColor = Colors.White, FontSize = 16, HorizontalTextAlignment = TextAlignment.Center };
		mensagem.SetBinding(Label.TextProperty, new Binding(nameof(IndicadorEspera.Mensagem)));

		Content = new Grid
		{
			BackgroundColor = Color.FromArgb("#40000000"),
			Children =
			{
				new Border
				{
					BackgroundColor = Color.FromArgb("#E6333333"),
					Stroke = Colors.Transparent,
					StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
					Padding = new Thickness(28, 20),
					MaximumWidthRequest = 420,
					HorizontalOptions = LayoutOptions.Center,
					VerticalOptions = LayoutOptions.Center,
					Content = new VerticalStackLayout { Spacing = 12, Children = { new ActivityIndicator { IsRunning = true, Color = Colors.White }, mensagem } },
				},
			},
		};
	}
}
