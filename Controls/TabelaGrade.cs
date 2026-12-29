using PegadaMVM.Behaviors;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Controls;

/// <summary>
/// Grade do Detalhe do Produto: Grade | Cx | Total | pais | tamanhos | folga. As medidas vao das do iPad de 9,7" as do
/// de 13". O fundo cinza aparece entre as celulas e desenha as divisorias.
/// </summary>
public class TabelaGrade : Grid
{
	private const int ColunasFixas = 4;
	private const int MinimoTamanhos = 12;
	private const double AlturaOriginal = 24;

	private static readonly Color CorCabecalho = Color.FromArgb("#9E9E9E");
	private static readonly Color CorSelecionada = Color.FromArgb("#CCCCCC");

	private readonly ProdutoDetalheViewModel _viewModel;
	private readonly double _fonte = EscalaTela.Entre(17, 20);
	private readonly double _celula = EscalaTela.Entre(41, 50);

	public TabelaGrade(ProdutoDetalheViewModel viewModel)
	{
		_viewModel = viewModel;
		BindingContext = viewModel;
		ColumnSpacing = 1;
		RowSpacing = 0;
		VerticalOptions = LayoutOptions.Start;
		BackgroundColor = Color.FromArgb("#BDBDBD");

		viewModel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(ProdutoDetalheViewModel.Grade))
				Montar();
		};
		Montar();
	}

	public static double AlturaCabecalho => EscalaTela.Entre(30, 36);

	private void Montar()
	{
		var grade = _viewModel.Grade;
		Children.Clear();
		if (grade.Count == 0)
			return;

		var estrangeiro = grade.Any(g => !string.IsNullOrEmpty(g.DescricaoOriginal));
		var tamanhos = Math.Max(MinimoTamanhos, grade.Count);
		var folga = ColunasFixas + tamanhos;

		RowDefinitions = [new(estrangeiro ? AlturaOriginal : 0), new(AlturaCabecalho), new(EscalaTela.Entre(40, 48)), new(1)];
		ColumnDefinitions = [new(EscalaTela.Entre(54, 64)), new(_celula), new(EscalaTela.Entre(50, 60)), new(_celula)];
		for (var i = 0; i < tamanhos; i++)
			ColumnDefinitions.Add(new ColumnDefinition(_celula));
		ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

		if (estrangeiro)
			MontarTamanhosOriginais(grade, tamanhos, folga);

		Cabecalho(1, 0, Traducao.Instancia["CarrinhoBtnGrade"], FonteQueCabe(Traducao.Instancia["CarrinhoBtnGrade"], 5));
		Cabecalho(1, 1, Traducao.Instancia["ProdutoDetalheLblCx"], FonteQueCabe(Traducao.Instancia["ProdutoDetalheLblCx"], 3));
		Cabecalho(1, 2, Traducao.Instancia["ProdutoDetalheLblTotal"], _fonte);
		Cabecalho(1, 3, estrangeiro ? "EX" : "BR", _fonte);
		for (var i = 0; i < tamanhos; i++)
			Cabecalho(1, ColunasFixas + i, grade.ElementAtOrDefault(i)?.Descricao, _fonte);
		this.Add(new BoxView { Color = CorCabecalho }, folga, 1);

		if (estrangeiro)
			AdicionarLargo(new BoxView { Color = Colors.White, HeightRequest = 1, VerticalOptions = LayoutOptions.Start }, 1, folga);

		this.Add(CriarCalculadora(), 0, 2);
		this.Add(CriarCelula(_viewModel.Caixas), 1, 2);
		this.Add(CriarTotal(), 2, 2);
		this.Add(new BoxView { Color = Colors.White }, 3, 2);
		for (var i = 0; i < tamanhos; i++)
			this.Add(i < grade.Count ? CriarCelula(grade[i]) : new BoxView { Color = Colors.White }, ColunasFixas + i, 2);
		this.Add(new BoxView { Color = Colors.White }, folga, 2);

		AdicionarLargo(new BoxView { Color = CorCabecalho }, 3, folga);
	}

	/// <summary>Cliente de outro pais: o tamanho brasileiro fica em cima do tamanho dele.</summary>
	private void MontarTamanhosOriginais(IReadOnlyList<GradeTamanho> grade, int tamanhos, int folga)
	{
		var fonte = EscalaTela.Entre(17, 18);
		AdicionarLargo(new BoxView { Color = CorCabecalho }, 0, 2);
		Cabecalho(0, 3, "BR", fonte);
		for (var i = 0; i < tamanhos; i++)
			Cabecalho(0, ColunasFixas + i, grade.ElementAtOrDefault(i)?.DescricaoOriginal, fonte);
		this.Add(new BoxView { Color = CorCabecalho }, folga, 0);
	}

	/// <summary>Traducoes mais longas ("Size Run") usam fonte menor e quebram em duas linhas.</summary>
	private double FonteQueCabe(string texto, int letras) => texto.Length > letras ? EscalaTela.Entre(12, 14) : _fonte;

	private void AdicionarLargo(View view, int linha, int ultimaColuna)
	{
		this.Add(view, 0, linha);
		SetColumnSpan((BindableObject)view, ultimaColuna + 1);
	}

	private void Cabecalho(int linha, int coluna, string? texto, double fonte) => this.Add(new Label
	{
		Text = texto,
		FontSize = fonte,
		FontAttributes = FontAttributes.Bold,
		TextColor = Colors.White,
		BackgroundColor = CorCabecalho,
		LineBreakMode = LineBreakMode.WordWrap,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
	}, coluna, linha);

	private Label CriarTexto() => new()
	{
		FontSize = _fonte,
		FontFamily = "RobotoRegular",
		TextColor = Colors.Black,
		BackgroundColor = Colors.White,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
	};

	private Label CriarTotal()
	{
		var total = CriarTexto();
		total.SetBinding(Label.TextProperty, new Binding(nameof(ProdutoDetalheViewModel.TotalPares)));
		return total;
	}

	private Label CriarCelula(GradeTamanho tamanho)
	{
		var celula = CriarTexto();
		celula.BindingContext = tamanho;
		celula.SetBinding(Label.TextProperty, new Binding(nameof(GradeTamanho.Qtd)));
		celula.Triggers.Add(new DataTrigger(typeof(Label))
		{
			Binding = new Binding(nameof(GradeTamanho.Selecionado)),
			Value = true,
			Setters = { new Setter { Property = BackgroundColorProperty, Value = CorSelecionada } },
		});
		ToqueLongo.Adicionar(celula, () => _viewModel.Editor.TocarCommand.Execute(tamanho), () => _viewModel.Editor.ZerarCommand.Execute(tamanho));
		return celula;
	}

	/// <summary>Abre o teclado; some enquanto ele esta aberto.</summary>
	private Grid CriarCalculadora()
	{
		var lado = EscalaTela.Entre(26, 32);
		var icone = new Image
		{
			Source = "icon_calculadora.png",
			WidthRequest = lado,
			HeightRequest = lado,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			InputTransparent = true,
			BindingContext = _viewModel.Editor,
		};
		icone.SetBinding(IsVisibleProperty, new Binding(nameof(EditorGrade.TecladoVisivel), converter: new Converters.InvertedBoolConverter()));

		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) =>
		{
			if (!_viewModel.Editor.TecladoVisivel)
				_viewModel.Editor.AlternarTecladoCommand.Execute(null);
		};
		var fundo = new Grid { BackgroundColor = Colors.White, Children = { icone } };
		fundo.GestureRecognizers.Add(toque);
		return fundo;
	}
}
