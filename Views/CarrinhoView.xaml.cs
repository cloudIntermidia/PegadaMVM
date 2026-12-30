using System.ComponentModel;
using PegadaMVM.Behaviors;
using PegadaMVM.Controls;
using PegadaMVM.Converters;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class CarrinhoView : ContentView
{
	private const double LadoMarca = 25;
	private const string Fonte = "RobotoRegular";

	/// <summary>Espaco que o iOS deixa entre o cabecalho e a primeira linha das listas do PegadaMV.</summary>
	private const double EspacoAntesDaLista = 21.5;

	/// <summary>Folga entre os blocos da tela.</summary>
	private const double EspacoBlocos = 6;
	private const double EspacoAntesDaBarra = 15;

	private static readonly Color CorCabecalho = Color.FromArgb("#D8D8D8");
	private static readonly Color CorDestaque = Color.FromArgb("#D1D1D6");
	private static readonly Color CorSeparador = Color.FromArgb("#C8C7CC");
	private static readonly BoolParaImagemConverter Marca = new();

	/// <summary>Coluna de texto: chave do cabecalho, largura, campo da linha e fonte. Encolhe em vez de cortar com Ajustavel.</summary>
	private sealed record Coluna(string Chave, GridLength Largura, string Campo, double Fonte, bool Ajustavel = false, int Linhas = 1,
		string? Formato = null, TextAlignment Alinhamento = TextAlignment.Center);

	private readonly CarrinhoViewModel _viewModel;

	public CarrinhoView(CarrinhoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;

		AreaCarrinhos.Content = MontarTabela(30, CriarColunasCarrinho(), Px(30),
			nameof(CarrinhoViewModel.TodosCarrinhosMarcados), viewModel.MarcarTodosCarrinhosCommand, nameof(CarrinhoViewModel.Carrinhos), CriarLinhaCarrinho);
		AreaItens.Content = MontarTabela(35, CriarColunasItem(), Px(35),
			nameof(CarrinhoViewModel.TodosItensMarcados), viewModel.MarcarTodosItensCommand, nameof(CarrinhoViewModel.Itens), CriarLinhaItem);

		var foto = new FotoProduto { MaiorLado = 500, WidthRequest = Px(190), HorizontalOptions = LayoutOptions.End };
		foto.SetBinding(FotoProduto.CodigoProperty, new Binding($"{nameof(CarrinhoViewModel.ItemSelecionado)}.{nameof(ItemCarrinho.CodProdutoFoto)}"));
		AdicionarGatilho(foto, nameof(CarrinhoViewModel.ItemSelecionado), IsVisibleProperty, false, null);
		AreaFoto.Content = foto;

		AplicarMedidas();
		BotaoVerCritica.Text = PrimeiraMaiuscula(Traducao.Instancia["PedidoTela_Global_VerCritica"]);
		BotaoEmail.Text = PrimeiraMaiuscula(Traducao.Instancia["PedidoTela_Global_EnviarPEmail"]);
		EspacoGrade.SizeChanged += (_, _) => AjustarLarguraGrade();

		Loaded += (_, _) => _viewModel.AparecerCommand.Execute(null);
		Unloaded += (_, _) => _viewModel.Desaparecer();
		_viewModel.PropertyChanged += AoMudarEstado;
		EncostarBotoes();
	}

	private static double Px(double medida) => Math.Round(medida * EscalaTela.Fator, 1);

	private static string PrimeiraMaiuscula(string texto) => texto.Length == 0 ? texto : char.ToUpper(texto[0]) + texto[1..].ToLower();

	private void AplicarMedidas()
	{
		Corpo.RowSpacing = Px(EspacoBlocos);
		Corpo.Padding = new Thickness(0, Px(EspacoBlocos), 0, Px(EspacoAntesDaBarra));

		var botoesItem = BotoesItem.Children.OfType<HorizontalStackLayout>().ToList();
		foreach (var botao in BotoesCarrinho.Children.Concat(botoesItem.SelectMany(l => l.Children)).OfType<Button>())
		{
			botao.HeightRequest = Px(40);
			botao.FontSize = Px(12);
		}

		// Altura fixa: a lista de itens nao pula quando os botoes aparecem.
		BotoesCarrinho.ColumnSpacing = Px(11);
		BotoesCarrinho.Margin = new Thickness(Px(15), Px(5));
		BotoesCarrinho.HeightRequest = Px(40);

		BotoesItem.Spacing = Px(10);
		BotoesItem.Margin = new Thickness(0, 0, Px(40), 0);
		foreach (var linha in botoesItem)
		{
			linha.Spacing = Px(6);
			foreach (var botao in linha.Children.OfType<Button>())
				botao.WidthRequest = Px(150);
		}

		Rodape.HeightRequest = Px(104);
		Rodape.Padding = new Thickness(Px(20), Px(5));
		AreaFoto.WidthRequest = Px(200);
		AreaFoto.Margin = new Thickness(Px(20), 0, 0, 0);
	}

	private void AoMudarEstado(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(CarrinhoViewModel.Acoes):
				EncostarBotoes();
				break;
			case nameof(CarrinhoViewModel.Grade):
				MontarGrade();
				break;
		}
	}

	/// <summary>Os botoes visiveis ocupam as ultimas das sete colunas.</summary>
	private void EncostarBotoes()
	{
		var acoes = _viewModel.Acoes;
		bool[] visiveis = [acoes.Copiar, acoes.VerCritica, acoes.Fechamento, acoes.Transmitir, acoes.Cancelar, acoes.Imprimir, acoes.Email];
		var coluna = visiveis.Length - visiveis.Count(v => v);
		for (var i = 0; i < visiveis.Length; i++)
			if (visiveis[i])
				Grid.SetColumn((Button)BotoesCarrinho.Children[i], coluna++);
	}

	// ------------------------------------------------------------------ Tabelas

	private static GridLength Peso(double peso) => new(peso, GridUnitType.Star);

	private static Coluna[] CriarColunasCarrinho() =>
	[
		new("CarrinhoHeaderPedidoAFV", Px(70), nameof(Carrinho.CodCarrinho), 13, Ajustavel: true),
		new("CarrinhoHeaderPreposto", Px(130), nameof(Carrinho.Preposto), 13),
		new("CarrinhoHeaderCliente", Peso(1.5), nameof(Carrinho.ClienteUI), 10, Linhas: 2),
		new("CarrinhoHeaderCondPagto", Peso(0.8), nameof(Carrinho.CondicaoPagamento), 13, Linhas: 2),
		new("CarrinhoHeaderTipo", Peso(0.8), nameof(Carrinho.TipoPedido), 13, Ajustavel: true, Linhas: 2),
		new("CarrinhoHeaderSituacao", Peso(0.8), nameof(Carrinho.Situacao), 13, Linhas: 2),
		new("CarrinhoHeaderFaturamento", Peso(0.8), nameof(Carrinho.DataEntrega), 13, Formato: "{0:dd/MM/yyyy}"),
		new("CarrinhoHeaderQtd", Peso(0.5), nameof(Carrinho.QtdTotal), 13),
		new("CarrinhoHeaderValorTotal", Peso(0.8), nameof(Carrinho.ValorTotalTexto), 13),
		new("CarrinhoHeaderValorLiquido", Peso(0.8), nameof(Carrinho.ValorTotalLiquidoTexto), 13),
	];

	private static Coluna[] CriarColunasItem() =>
	[
		new("CarrinhoItemHeaderItem", Px(35), nameof(ItemCarrinho.CodItemCarrinho), 13),
		new("CarrinhoItemHeaderModelo", Peso(0.5), nameof(ItemCarrinho.CodModelo), 13),
		new("CarrinhoItemHeaderCategoria", Peso(0.6), nameof(ItemCarrinho.Categoria), 13),
		new("CarrinhoItemHeaderDescricao", Peso(1.4), nameof(ItemCarrinho.Descricao), 13, Linhas: 2, Alinhamento: TextAlignment.Start),
		new("CarrinhoItemHeaderDataDisp", Peso(0.6), nameof(ItemCarrinho.DataDisponivel), 13, Ajustavel: true),
		new("CarrinhoItemHeaderCx", Peso(0.4), nameof(ItemCarrinho.QtdCaixa), 13),
		new("CarrinhoItemHeaderTotCx", Peso(0.4), nameof(ItemCarrinho.QtdTotalNaCaixa), 13),
		new("CarrinhoItemHeaderMarkupCliente", Peso(0.4), nameof(ItemCarrinho.MarkupClienteTexto), 13),
		new("CarrinhoItemHeaderMarkupAplicado", Peso(0.4), nameof(ItemCarrinho.MarkupAplicadoTexto), 13),
		new("CarrinhoItemHeaderPreco", Peso(0.5), nameof(ItemCarrinho.ValorUnitarioTexto), 13),
		new("CarrinhoItemHeaderDescTotal", Peso(0.5), nameof(ItemCarrinho.DescontoTexto), 13),
		new("CarrinhoItemHeaderPrecoLiq", Peso(0.5), nameof(ItemCarrinho.ValorUnitarioLiquidoTexto), 13),
		new("CarrinhoHeaderValorTotal", Peso(0.6), nameof(ItemCarrinho.ValorTotalTexto), 13),
		new("CarrinhoItemHeaderValorTotLiq", Peso(0.6), nameof(ItemCarrinho.ValorTotalLiquidoTexto), 13),
	];

	private Grid MontarTabela(double alturaCabecalho, Coluna[] colunas, double larguraMarca, string campoTodos, System.Windows.Input.ICommand marcarTodos,
		string campoLista, Func<Grid> criarLinha)
	{
		var cabecalho = CriarGrade(colunas, larguraMarca, Px(1));
		cabecalho.HeightRequest = Px(alturaCabecalho);
		cabecalho.Add(new Grid { BackgroundColor = CorCabecalho, Children = { CriarMarca(campoTodos, () => marcarTodos.Execute(null)) } });
		for (var i = 0; i < colunas.Length; i++)
			cabecalho.Add(new RotuloAjustavel
			{
				Text = Traducao.Instancia[colunas[i].Chave],
				FontSize = Px(11),
				FontFamily = Fonte,
				TextColor = Colors.Black,
				BackgroundColor = CorCabecalho,
				MaxLines = 2,
				HorizontalTextAlignment = TextAlignment.Center,
				VerticalTextAlignment = TextAlignment.Center,
			}, i + 1);

		var lista = new CollectionView
		{
			SelectionMode = SelectionMode.None,
			ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem,
			ItemTemplate = new DataTemplate(criarLinha),
			Header = new BoxView { Color = Colors.Transparent, HeightRequest = EspacoAntesDaLista },
		};
		lista.SetBinding(ItemsView.ItemsSourceProperty, new Binding(campoLista));

		var tabela = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
		tabela.Add(cabecalho);
		tabela.Add(lista, 0, 1);
		return tabela;
	}

	private static Grid CriarGrade(Coluna[] colunas, double larguraMarca, double espaco)
	{
		var grade = new Grid { ColumnSpacing = espaco, ColumnDefinitions = [new(larguraMarca)] };
		foreach (var coluna in colunas)
			grade.ColumnDefinitions.Add(new ColumnDefinition(coluna.Largura));
		return grade;
	}

	private static Image CriarMarca(string campo, Action tocar)
	{
		var marca = new Image { WidthRequest = Px(LadoMarca), HeightRequest = Px(LadoMarca), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		marca.SetBinding(Image.SourceProperty, new Binding(campo, converter: Marca, converterParameter: "icon_check_off.png,icon_check_on.png"));
		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) => tocar();
		marca.GestureRecognizers.Add(toque);
		return marca;
	}

	/// <summary>Linha cinza quando destacada; o texto fica vermelho com campoVermelho.</summary>
	private static Grid CriarLinha(Coluna[] colunas, double larguraMarca, string campoVermelho, Action<object> tocar, Action<object> marcar)
	{
		var linha = CriarGrade(colunas, larguraMarca, Px(6));
		linha.HeightRequest = Math.Round(Px(44)) + 0.5;
		linha.BackgroundColor = Colors.White;
		AdicionarGatilho(linha, "Destacado", BackgroundColorProperty, CorDestaque);

		linha.Add(CriarMarca("Marcado", () => marcar(linha.BindingContext)));
		for (var i = 0; i < colunas.Length; i++)
		{
			var coluna = colunas[i];
			var texto = coluna.Ajustavel ? new RotuloAjustavel() : new Label();
			texto.FontFamily = Fonte;
			texto.FontSize = Px(coluna.Fonte);
			texto.TextColor = Colors.Black;
			texto.MaxLines = coluna.Linhas;
			texto.LineBreakMode = LineBreakMode.TailTruncation;
			texto.HorizontalTextAlignment = coluna.Alinhamento;
			texto.VerticalTextAlignment = TextAlignment.Center;
			texto.SetBinding(Label.TextProperty, new Binding(coluna.Campo, stringFormat: coluna.Formato));
			AdicionarGatilho(texto, campoVermelho, Label.TextColorProperty, Colors.Red);
			linha.Add(texto, i + 1);
		}

		var separador = new BoxView { Color = CorSeparador, HeightRequest = 0.5, VerticalOptions = LayoutOptions.End, InputTransparent = true };
		Grid.SetColumnSpan(separador, colunas.Length + 1);
		linha.Add(separador);

		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) => tocar(linha.BindingContext);
		linha.GestureRecognizers.Add(toque);
		return linha;
	}

	private static void AdicionarGatilho(VisualElement view, string campo, BindableProperty propriedade, object valor) =>
		AdicionarGatilho(view, campo, propriedade, valor, true);

	private static void AdicionarGatilho(VisualElement view, string campo, BindableProperty propriedade, object valor, object? quando) =>
		view.Triggers.Add(new DataTrigger(view.GetType())
		{
			Binding = new Binding(campo),
			Value = quando,
			Setters = { new Setter { Property = propriedade, Value = valor } },
		});

	private Grid CriarLinhaCarrinho()
	{
		var colunas = CriarColunasCarrinho();
		var linha = CriarLinha(colunas, Px(30), nameof(Carrinho.Criticado),
			c => _viewModel.TocarCarrinhoCommand.Execute(c), c => _viewModel.MarcarCarrinhoCommand.Execute(c));
		linha.Padding = new Thickness(0, Px(10), 0, 0);
		AdicionarGatilho(linha, nameof(Carrinho.IndBloqueado), BackgroundColorProperty, Colors.Red);

		// Faltando a grade de algum item, o icone fica no lugar da quantidade.
		var coluna = Array.FindIndex(colunas, c => c.Campo == nameof(Carrinho.QtdTotal)) + 1;
		var quantidade = linha.Children.OfType<Label>().First(l => Grid.GetColumn(l) == coluna);
		AdicionarGatilho(quantidade, nameof(Carrinho.TemItemSemGrade), IsVisibleProperty, false);
		var semGrade = new Image { Source = "sem_grade.png", WidthRequest = Px(26), HeightRequest = Px(26), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		semGrade.SetBinding(IsVisibleProperty, new Binding(nameof(Carrinho.TemItemSemGrade)));
		semGrade.GestureRecognizers.Add(new TapGestureRecognizer { Command = _viewModel.AvisarSemGradeCommand });
		linha.Add(semGrade, coluna);
		return linha;
	}

	private Grid CriarLinhaItem() => CriarLinha(CriarColunasItem(), Px(35), nameof(ItemCarrinho.ItemSemGrade),
		i => _viewModel.TocarItemCommand.Execute(i), i => _viewModel.MarcarItemCommand.Execute(i));

	// ------------------------------------------------------------------ Grade do item

	/// <summary>Tamanhos e quantidades; cliente de outro pais ve tambem o tamanho brasileiro, com BR e EX na primeira coluna.</summary>
	private void MontarGrade()
	{
		AreaGrade.Children.Clear();
		AreaGrade.ColumnDefinitions.Clear();
		AreaGrade.RowDefinitions.Clear();
		var grade = _viewModel.Grade;
		if (grade.Count == 0)
			return;

		var estrangeira = _viewModel.GradeEstrangeira;
		var linhas = estrangeira ? 3 : 2;
		var recuo = estrangeira ? 1 : 0;
		for (var i = 0; i < linhas; i++)
			AreaGrade.RowDefinitions.Add(new RowDefinition(Px(30)));
		for (var i = 0; i < grade.Count + recuo; i++)
			AreaGrade.ColumnDefinitions.Add(new ColumnDefinition());
		AjustarLarguraGrade();

		if (estrangeira)
		{
			AreaGrade.Add(CriarCelula("BR", titulo: true), 0, 0);
			AreaGrade.Add(CriarCelula("EX", titulo: true), 0, 1);
		}

		for (var i = 0; i < grade.Count; i++)
		{
			if (estrangeira)
				AreaGrade.Add(CriarCelula(grade[i].DescricaoOriginal, titulo: true), i + recuo, 0);
			AreaGrade.Add(CriarCelula(grade[i].Descricao, titulo: true, negrito: !estrangeira), i + recuo, linhas - 2);
			AreaGrade.Add(CriarCelula(grade[i].Qtd.ToString(), titulo: false), i + recuo, linhas - 1);
		}
	}

	/// <summary>As colunas encolhem ate caber ao lado dos botoes; abaixo do minimo a grade rola.</summary>
	private void AjustarLarguraGrade()
	{
		var colunas = AreaGrade.ColumnDefinitions.Count;
		var espaco = EspacoGrade.Width;
		if (colunas == 0 || espaco <= 0)
			return;

		var largura = Math.Clamp(espaco / colunas, Px(30), Px(50));
		foreach (var coluna in AreaGrade.ColumnDefinitions)
			coluna.Width = largura;
		// O ScrollView nao encolhe sozinho quando a grade diminui.
		RolagemGrade.WidthRequest = Math.Min(largura * colunas, espaco);
	}

	private static Grid CriarCelula(string? texto, bool titulo, bool negrito = false) => new()
	{
		BackgroundColor = Color.FromArgb(titulo ? "#8E8E8E" : "#F0F0F0"),
		Children =
		{
			new BoxView { Color = titulo ? Colors.White : Color.FromArgb("#D0D0D0"), WidthRequest = 1, HorizontalOptions = LayoutOptions.Start },
			new Label
			{
				Text = texto,
				FontSize = Px(17),
				FontAttributes = negrito ? FontAttributes.Bold : FontAttributes.None,
				TextColor = titulo ? Colors.White : Color.FromArgb("#444444"),
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
			},
		},
	};
}
