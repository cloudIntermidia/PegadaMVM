using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using Microsoft.Maui.Layouts;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using Entry = Microsoft.Maui.Controls.Entry;

namespace PegadaMVM.Views;

/// <summary>Janela "Envio de Pedido" (EnvioPedidoExcelView do PegadaMV): manda a planilha dos pedidos marcados por e-mail.</summary>
public class EnvioPlanilhaPedidoPage : ContentPage
{
	private static readonly Color CorBarra = Color.FromArgb("#0F2F78");

	private readonly PlanilhaPedidoService _planilhaService;
	private readonly IReadOnlyList<Pedido> _pedidos;
	private readonly IndicadorEspera _espera = new();
	private readonly Switch _somenteDigitados = new();
	private readonly Entry _email = new() { FontSize = 14, TextColor = Colors.Black, BackgroundColor = Colors.White, Keyboard = Keyboard.Email, IsTextPredictionEnabled = false };
	private readonly Button _enviar;

	public EnvioPlanilhaPedidoPage(PlanilhaPedidoService planilhaService, IReadOnlyList<Pedido> pedidos)
	{
		_planilhaService = planilhaService;
		_pedidos = pedidos;
		BackgroundColor = Color.FromArgb("#66000000");
		On<Microsoft.Maui.Controls.PlatformConfiguration.iOS>().SetModalPresentationStyle(UIModalPresentationStyle.OverFullScreen);

		var rotuloEmail = Rotulo("EnvioPedidoExcelEmail", 17, TextAlignment.Start);
		var campoEmail = new Border
		{
			Stroke = Color.FromArgb("#CCCCCC"),
			StrokeThickness = 1,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 5 },
			Padding = new Thickness(6, 0),
			Content = _email,
		};
		campoEmail.IsVisible = rotuloEmail.IsVisible = false;
		_somenteDigitados.Toggled += (_, e) =>
		{
			campoEmail.IsVisible = rotuloEmail.IsVisible = e.Value;
			if (!e.Value)
				_email.Text = string.Empty;
		};

		var corpo = new AbsoluteLayout();
		Colocar(corpo, Rotulo("EnvioPedidoExcelTexto", 14, TextAlignment.Center), 15, 8, 371, 63);
		Colocar(corpo, Rotulo("EnvioPedidoExcelSomenteDigitados", 14, TextAlignment.End), 62, 88, 269, 29);
		Colocar(corpo, _somenteDigitados, 333, 86, 51, 31);
		Colocar(corpo, rotuloEmail, 9, 109, 83, 29);
		Colocar(corpo, campoEmail, 9, 137, 382, 34);

		var cancelar = Botao("EnvioPedidoExcelCancelar");
		cancelar.Clicked += async (_, _) => await Dialogo.FecharModalAsync();
		_enviar = Botao("EnvioPedidoExcelEnviar");
		_enviar.Clicked += async (_, _) => await Dialogo.ProtegerAsync(EnviarAsync);
		var rodape = new Grid { BackgroundColor = CorBarra, ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Star)] };
		rodape.Add(cancelar);
		rodape.Add(new BoxView { Color = Colors.White, WidthRequest = 1, Margin = new Thickness(0, 5) }, 1);
		rodape.Add(_enviar, 2);

		var janela = new Grid { RowDefinitions = [new(46), new(GridLength.Star), new(46)] };
		janela.Add(new Label
		{
			Text = Traducao.Instancia["EnvioPedidoExcelTitulo"],
			FontSize = 17,
			FontAttributes = FontAttributes.Bold,
			TextColor = Colors.White,
			BackgroundColor = CorBarra,
			HorizontalTextAlignment = TextAlignment.Center,
			VerticalTextAlignment = TextAlignment.Center,
		});
		janela.Add(corpo, 0, 1);
		janela.Add(rodape, 0, 2);

		Content = new Grid
		{
			new Border
			{
				WidthRequest = 400,
				HeightRequest = 280,
				BackgroundColor = Colors.White,
				StrokeThickness = 0,
				StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
				Content = janela,
			},
			new EsperaView { BindingContext = _espera },
		};
	}

	private static Label Rotulo(string chave, double fonte, TextAlignment alinhamento) => new()
	{
		Text = Traducao.Instancia[chave],
		FontSize = fonte,
		TextColor = Colors.Black,
		HorizontalTextAlignment = alinhamento,
		VerticalTextAlignment = TextAlignment.Center,
	};

	private static Button Botao(string chave) => new()
	{
		Text = Traducao.Instancia[chave],
		FontSize = 15,
		TextColor = Colors.White,
		BackgroundColor = Colors.Transparent,
		CornerRadius = 0,
	};

	private static void Colocar(AbsoluteLayout area, View view, double x, double y, double largura, double altura)
	{
		AbsoluteLayout.SetLayoutBounds(view, new Rect(x, y, largura, altura));
		area.Add(view);
	}

	private async Task EnviarAsync()
	{
		_enviar.IsEnabled = false;
		try
		{
			string mensagem;
			try
			{
				var enviado = false;
				await _espera.ExecutarAsync(string.Empty, async () => enviado = await _planilhaService.EnviarAsync(_pedidos, _email.Text?.Trim(), _somenteDigitados.IsToggled));
				mensagem = Traducao.Instancia[enviado ? "EnvioPedidoExcelSucesso" : "EnvioPedidoExcelErro"];
			}
			catch (Exception ex)
			{
				mensagem = ex.Message;
			}

			await Dialogo.AvisarAsync(mensagem, Traducao.Instancia["EnvioPedidoExcelTitulo"]);
			await Dialogo.FecharModalAsync();
		}
		finally
		{
			_enviar.IsEnabled = true;
		}
	}
}
