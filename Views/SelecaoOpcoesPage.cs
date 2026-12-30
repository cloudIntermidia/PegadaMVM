using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using PegadaMVM.Controls;
using PegadaMVM.Converters;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.Views;

/// <summary>Uma opcao da lista, com a marca da escolha multipla.</summary>
public partial class OpcaoMarcavel(OpcaoFiltro opcao, bool marcada) : ObservableObject
{
	public OpcaoFiltro Opcao { get; } = opcao;
	public string Descricao => Opcao.Descricao;

	[ObservableProperty]
	private bool marcado = marcada;
}

/// <summary>
/// Janela de opcoes com pesquisa (GenericSelecaoView do PegadaMV), no meio da tela. Na escolha unica fecha ao tocar numa
/// opcao; na multipla fica aberta e fecha tocando fora.
/// </summary>
public class SelecaoOpcoesPage : ContentPage
{
	private const double AlturaItem = 44;
	private static readonly BoolParaImagemConverter Marca = new();

	private readonly List<OpcaoMarcavel> _opcoes;
	private readonly bool _multipla;
	private readonly Action<OpcaoMarcavel, IReadOnlyList<OpcaoMarcavel>> _aoTocar;
	private readonly CollectionView _lista;
	private readonly Border _quadro;
	private bool _fechando;

	private SelecaoOpcoesPage(List<OpcaoMarcavel> opcoes, bool multipla, Action<OpcaoMarcavel, IReadOnlyList<OpcaoMarcavel>> aoTocar)
	{
		_opcoes = opcoes;
		_multipla = multipla;
		_aoTocar = aoTocar;
		BackgroundColor = Color.FromArgb("#80000000");
		On<Microsoft.Maui.Controls.PlatformConfiguration.iOS>().SetModalPresentationStyle(UIModalPresentationStyle.OverFullScreen);

		var pesquisa = new EntrySemBorda { Placeholder = "Pesquisar...", FontSize = 15, TextColor = Color.FromArgb("#333333"), PlaceholderColor = Color.FromArgb("#8A8F99"), IsTextPredictionEnabled = false, IsSpellCheckEnabled = false };
		pesquisa.TextChanged += (_, e) => Filtrar(e.NewTextValue);

		_lista = new CollectionView
		{
			SelectionMode = SelectionMode.None,
			ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem,
			ItemTemplate = new DataTemplate(CriarItem),
			ItemsSource = opcoes,
		};

		var conteudo = new Grid { RowSpacing = 6, RowDefinitions = [new(38), new(GridLength.Star)] };
		conteudo.Add(new Border
		{
			BackgroundColor = Colors.White,
			Stroke = Color.FromArgb("#C9CCD3"),
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
			Padding = new Thickness(10, 0),
			Content = pesquisa,
		});
		conteudo.Add(_lista, 0, 1);

		_quadro = new Border
		{
			BackgroundColor = Color.FromArgb("#D5D7DE"),
			Stroke = Colors.Silver,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
			Padding = 14,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			Content = conteudo,
		};

		var fundo = new BoxView { Color = Colors.Transparent };
		var toque = new TapGestureRecognizer();
		toque.Tapped += async (_, _) => await FecharAsync();
		fundo.GestureRecognizers.Add(toque);
		Content = new Grid { IgnoreSafeArea = true, Children = { fundo, _quadro } };
		SizeChanged += (_, _) => Dimensionar();
	}

	/// <summary>Devolve a opcao tocada.</summary>
	public static Task AbrirUnicaAsync(IEnumerable<OpcaoFiltro> opcoes, Action<OpcaoFiltro> aoEscolher) =>
		Dialogo.AbrirModalAsync(new SelecaoOpcoesPage(opcoes.Select(o => new OpcaoMarcavel(o, false)).ToList(), false, (opcao, _) => aoEscolher(opcao.Opcao)));

	/// <summary>Avisa a cada toque, ja com a marca trocada.</summary>
	public static Task AbrirMultiplaAsync(IEnumerable<OpcaoFiltro> opcoes, ICollection<string> marcadas, Action<OpcaoMarcavel, IReadOnlyList<OpcaoMarcavel>> aoTocar) =>
		Dialogo.AbrirModalAsync(new SelecaoOpcoesPage(opcoes.Select(o => new OpcaoMarcavel(o, marcadas.Contains(o.Codigo))).ToList(), true, aoTocar));

	private void Dimensionar()
	{
		if (Width <= 0 || Height <= 0)
			return;

		// Largura pelo texto mais longo, estimada: medir um Label fora da tela devolve zero no iOS.
		var maiorTexto = _opcoes.Count == 0 ? 0 : _opcoes.Max(o => o.Descricao?.Length ?? 0);
		_quadro.WidthRequest = Math.Clamp(maiorTexto * 9.5 + (_multipla ? 110 : 70), 220, Width * 0.7);
		_quadro.HeightRequest = Math.Round(Height * 0.38);
	}

	private Grid CriarItem()
	{
		var texto = new Label { FontSize = 16, FontFamily = "RobotoRegular", TextColor = Color.FromArgb("#333333"), VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation };
		texto.SetBinding(Label.TextProperty, new Binding(nameof(OpcaoMarcavel.Descricao)));

		var linha = new Grid { ColumnSpacing = 12, ColumnDefinitions = [new(_multipla ? GridLength.Auto : 0), new(GridLength.Star)] };
		if (_multipla)
		{
			var marca = new Image { WidthRequest = 20, HeightRequest = 20, VerticalOptions = LayoutOptions.Center };
			marca.SetBinding(Image.SourceProperty, new Binding(nameof(OpcaoMarcavel.Marcado), converter: Marca, converterParameter: "icon_check_off.png,icon_check_on.png"));
			linha.Add(marca);
		}
		linha.Add(texto, 1);

		var item = new Grid
		{
			HeightRequest = AlturaItem,
			Padding = new Thickness(0, 4),
			Children =
			{
				new Border
				{
					BackgroundColor = Colors.White,
					Stroke = Color.FromArgb("#C9CCD3"),
					StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
					Padding = new Thickness(_multipla ? 12 : 0, 0, 12, 0),
					InputTransparent = true,
					Content = linha,
				},
			},
		};

		var toque = new TapGestureRecognizer();
		toque.Tapped += async (_, _) => await TocarAsync(item.BindingContext as OpcaoMarcavel);
		item.GestureRecognizers.Add(toque);
		return item;
	}

	private async Task TocarAsync(OpcaoMarcavel? opcao)
	{
		if (opcao is null || _fechando)
			return;

		if (!_multipla)
		{
			await FecharAsync();
			_aoTocar(opcao, _opcoes);
			return;
		}

		// (TODOS) marca ou desmarca a lista inteira, mesmo com pesquisa.
		var marcar = !opcao.Marcado;
		foreach (var alvo in opcao.Opcao.EhTodos ? _opcoes : [opcao])
			alvo.Marcado = marcar;
		_aoTocar(opcao, _opcoes);
	}

	private async Task FecharAsync()
	{
		if (_fechando)
			return;

		_fechando = true;
		await Dialogo.FecharModalAsync();
	}

	/// <summary>Sem diferenciar acentos nem maiusculas.</summary>
	private void Filtrar(string? pesquisa)
	{
		var texto = pesquisa?.Trim() ?? string.Empty;
		_lista.ItemsSource = texto.Length == 0
			? _opcoes
			: _opcoes.Where(o => CultureInfo.InvariantCulture.CompareInfo.IndexOf(
				o.Descricao ?? string.Empty, texto, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToList();
	}
}
