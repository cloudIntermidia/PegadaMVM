using System.Globalization;
using PegadaMVM.Models;

namespace PegadaMVM.Controls;

/// <summary>As opcoes de um combo e o que fazer com a escolhida. Com Ancora, a lista abre logo acima daquele campo.</summary>
public record PedidoOpcoes(IReadOnlyList<OpcaoFiltro> Opcoes, Action<OpcaoFiltro> AoEscolher, View? Ancora = null);

/// <summary>
/// Popup de escolha unica (GenericSelecaoView do PegadaMV). Abre quando Pedido recebe as opcoes e se fecha ao
/// escolher ou tocar fora. Lista comprida ganha pesquisa e fica no alto, livre do teclado.
/// </summary>
public class SeletorOpcoesView : ContentView
{
	private const double AlturaItem = 42;
	private const double AlturaPesquisa = 50;
	private const int MinimoParaPesquisar = 10;

	public static readonly BindableProperty PedidoProperty =
		BindableProperty.Create(nameof(Pedido), typeof(PedidoOpcoes), typeof(SeletorOpcoesView), null, BindingMode.TwoWay,
			propertyChanged: (view, _, _) => ((SeletorOpcoesView)view).Exibir());

	private readonly Entry _pesquisa = new()
	{
		Placeholder = "Pesquisar...",
		FontSize = 16,
		TextColor = Colors.Black,
		BackgroundColor = Colors.White,
		HeightRequest = AlturaPesquisa - 10,
		VerticalOptions = LayoutOptions.Start,
		IsTextPredictionEnabled = false,
	};

	private readonly CollectionView _lista = new() { SelectionMode = SelectionMode.None, ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem };
	private readonly Border _quadro;

	public SeletorOpcoesView()
	{
		IsVisible = false;
		_pesquisa.TextChanged += (_, _) => Filtrar();
		_lista.ItemTemplate = new DataTemplate(CriarItem);

		var fundo = new BoxView { Color = Color.FromArgb("#40000000") };
		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) => Fechar();
		fundo.GestureRecognizers.Add(toque);

		_quadro = new Border
		{
			BackgroundColor = Color.FromArgb("#D5D7DE"),
			Stroke = Colors.Silver,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
			Padding = 10,
			HorizontalOptions = LayoutOptions.Center,
			Content = new VerticalStackLayout { _pesquisa, _lista },
		};

		Content = new Grid { fundo, _quadro };
	}

	public PedidoOpcoes? Pedido
	{
		get => (PedidoOpcoes?)GetValue(PedidoProperty);
		set => SetValue(PedidoProperty, value);
	}

	private Grid CriarItem()
	{
		var texto = new Label { FontSize = 16, FontFamily = "RobotoRegular", TextColor = Color.FromArgb("#333333"), VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation };
		texto.SetBinding(Label.TextProperty, static (OpcaoFiltro o) => o.Descricao);

		var item = new Grid
		{
			HeightRequest = AlturaItem,
			Padding = new Thickness(2, 3),
			Children =
			{
				new Border
				{
					BackgroundColor = Colors.White,
					Stroke = Color.FromArgb("#C9CCD3"),
					StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
					Padding = new Thickness(12, 0),
					InputTransparent = true,
					Content = texto,
				},
			},
		};

		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) =>
		{
			// Guarda antes de fechar: um segundo toque ja nao encontra o pedido.
			if (item.BindingContext is OpcaoFiltro opcao && Pedido is { } pedido)
			{
				Fechar();
				pedido.AoEscolher(opcao);
			}
		};
		item.GestureRecognizers.Add(toque);
		return item;
	}

	private void Fechar()
	{
		_pesquisa.Unfocus();
		Pedido = null;
	}

	private void Exibir()
	{
		IsVisible = Pedido is not null;
		if (Pedido is not { } pedido)
			return;

		var temPesquisa = pedido.Opcoes.Count > MinimoParaPesquisar;
		_pesquisa.IsVisible = temPesquisa;
		_pesquisa.Text = string.Empty;
		Filtrar();

		// Largura pelo texto mais longo, estimada: medir um Label fora da tela devolve zero no iOS.
		var tela = Window?.Page is { Width: > 0 } pagina ? pagina.Bounds.Size : new Size(1024, 768);
		var maiorTexto = pedido.Opcoes.Max(o => o.Descricao?.Length ?? 0);
		var altura = Math.Min(pedido.Opcoes.Count * AlturaItem, tela.Height * 0.4);
		_lista.WidthRequest = Math.Clamp(maiorTexto * 10.5 + 40, tela.Width * 0.3, tela.Width * 0.8);
		_lista.HeightRequest = altura;
		_quadro.VerticalOptions = temPesquisa ? LayoutOptions.Start : LayoutOptions.Center;
		_quadro.Margin = new Thickness(0, temPesquisa ? tela.Height * 0.06 : 0, 0, 0);
		_quadro.HorizontalOptions = LayoutOptions.Center;

		if (pedido.Ancora is { } ancora && !temPesquisa && Parent is VisualElement area)
			AncorarAcima(ancora, area);
	}

	/// <summary>Mede pela area do pai, que o seletor ocupa inteira: oculto, ele mesmo ainda nao tem tamanho.</summary>
	private void AncorarAcima(View ancora, VisualElement area)
	{
		const double folga = 8;
		var (campo, origem) = (PosicaoNaTela(ancora), PosicaoNaTela(area));
		var largura = _lista.WidthRequest + _quadro.Padding.HorizontalThickness;
		var x = campo.X - origem.X + (ancora.Width - largura) / 2;

		_quadro.HorizontalOptions = LayoutOptions.Start;
		_quadro.VerticalOptions = LayoutOptions.End;
		_quadro.Margin = new Thickness(
			Math.Clamp(x, folga, Math.Max(folga, area.Width - largura - folga)), 0, 0,
			origem.Y + area.Height - campo.Y + folga);
	}

	private static Point PosicaoNaTela(VisualElement elemento)
	{
		var posicao = Point.Zero;
		for (Element? e = elemento; e is VisualElement v; e = e.Parent)
			posicao = posicao.Offset(v.X, v.Y);
		return posicao;
	}

	/// <summary>Sem diferenciar acentos nem maiusculas.</summary>
	private void Filtrar()
	{
		if (Pedido is not { } pedido)
			return;

		var texto = _pesquisa.Text?.Trim() ?? string.Empty;
		_lista.ItemsSource = texto.Length == 0
			? pedido.Opcoes
			: pedido.Opcoes.Where(o => CultureInfo.InvariantCulture.CompareInfo.IndexOf(
				o.Descricao ?? string.Empty, texto, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToList();
	}
}
