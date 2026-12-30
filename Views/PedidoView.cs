using System.ComponentModel;
using System.Windows.Input;
using Microsoft.Maui.Layouts;
using PegadaMVM.Behaviors;
using PegadaMVM.Controls;
using PegadaMVM.Converters;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

/// <summary>Negocio > Pedido. Medidas da tela do PegadaMV, desenhada para 1024 de largura.</summary>
public class PedidoView : ContentView
{
	/// <summary>Espaco que o iOS deixa entre o cabecalho e o primeiro item no PegadaMV.</summary>
	private const double EspacoAntesDosItens = 21.5;

	private static readonly Color CorBarra = Color.FromArgb("#D9D9D9");
	private static readonly Color CorTitulo = Color.FromArgb("#808080");
	private static readonly Color CorTotais = Color.FromArgb("#AAAAAA");
	private static readonly Color CorItemEscolhido = Color.FromArgb("#D1D1D6");
	private static readonly BoolParaImagemConverter Marca = new();

	private sealed record Coluna(string Chave, double Peso, string Campo, double Fonte = 10, double FonteTitulo = 13, int Linhas = 1, string? Formato = null, bool NoTopo = false, double Folga = 0);

	private static readonly Coluna[] ColunasPedido =
	[
		new("PedidoTela_PedidoVC_PedidoAFV", 91, nameof(Pedido.CodCarrinho)),
		new("PedidoTela_PedidoVC_PedidoERP", 81, nameof(Pedido.CodPedido)),
		new("PedidoTela_PedidoVC_OrdemCompra", 76, nameof(Pedido.OrdemCompra), 11, 12),
		new("PedidoTela_PedidoVC_Cliente", 211, nameof(Pedido.ClienteUI), 9, Linhas: 3, NoTopo: true),
		new("PedidoTela_PedidoVC_CondPgto", 73, nameof(Pedido.CondicaoPagamento)),
		new("PedidoTela_PedidoVC_TipoPedido", 47, nameof(Pedido.TipoPedido), FonteTitulo: 12, Linhas: 2),
		new("PedidoTela_PedidoVC_Situacao", 62, nameof(Pedido.Situacao)),
		new("PedidoTela_PedidoVC_Emissao", 67, nameof(Pedido.DataEmissao), Formato: "{0:dd/MM/yyyy}"),
		new("PedidoTela_CarrinhoTB_Faturamento", 66, nameof(Pedido.DataEntrega), Formato: "{0:dd/MM/yyyy}"),
		new("PedidoTela_PedidoVC_Qtd", 42, nameof(Pedido.QtdTotalItens), 11),
		new("PedidoTela_PedidoVC_Total", 71, nameof(Pedido.ValorTotalItensTexto), 11),
		new("PedidoTela_PedidoVC_TotalLiq", 69, nameof(Pedido.ValorLiquidoTexto), 11),
	];

	private static readonly Coluna[] ColunasItem =
	[
		new("PedidoTela_IPedidoTVC_Item", 34, nameof(ItemPedido.CodItemPedido)),
		new("PedidoTela_IPedidoTVC_Modelo", 60, nameof(ItemPedido.CodModelo)),
		new("PedidoTela_IPedidoTVC_Descricao", 171, nameof(ItemPedido.Descricao), FonteTitulo: 14, Linhas: 3, Folga: 5),
		new("PedidoTela_IPedidoTVC_Fabrica", 76, nameof(ItemPedido.Fabrica), Linhas: 2),
		new("PedidoTela_IPedidoTVC_SituacaoItem", 61, nameof(ItemPedido.SituacaoItem)),
		new("PedidoTela_IPedidoTVC_NF", 61, nameof(ItemPedido.NotaFiscal), FonteTitulo: 12),
		new("PedidoTela_IPedidoTVC_EmissaoNF", 61, nameof(ItemPedido.DataEmissaoNF), Formato: "{0:dd/MM/yyyy}"),
		new("PedidoTela_IPedidoTVC_Cxs", 31, nameof(ItemPedido.CaixasExibidas)),
		new("PedidoTela_IPedidoTVC_TotalCxs", 41, nameof(ItemPedido.TotalExibido)),
		new("PedidoTela_IPedidoTVC_Comissao", 41, nameof(ItemPedido.PercComissaoItem)),
		new("PedidoColMarkupCliente", 41, nameof(ItemPedido.MarkupCliente), FonteTitulo: 12),
		new("PedidoColMarkupAplicado", 51, nameof(ItemPedido.MarkupAplicado), FonteTitulo: 12),
		new("PedidoTela_IPedidoTVC_Preco", 49, nameof(ItemPedido.ValorUnitarioTexto), FonteTitulo: 12),
		new("PedidoColDescTotal", 61, nameof(ItemPedido.DescontoTexto)),
		new("PedidoTela_IPedidoTVC_PrecoLiquido", 53, nameof(ItemPedido.ValorUnitarioLiquidoTexto), FonteTitulo: 12),
		new("PedidoTela_IPedidoTVC_ValorTotal", 66, nameof(ItemPedido.ValorTotalTexto), FonteTitulo: 12),
		new("PedidoTela_IPedidoTVC_ValorTotalLiq", 66, nameof(ItemPedido.ValorTotalLiquidoTexto), FonteTitulo: 12),
	];

	private readonly PedidoViewModel _viewModel;
	private readonly Grid _grade = new() { ColumnSpacing = 1, RowSpacing = 1 };
	private readonly ScrollView _rolagemGrade;
	private readonly Button _botaoDesconto;
	private readonly Grid _painel;
	private FotoProduto? _foto;

	public PedidoView(PedidoViewModel viewModel)
	{
		BindingContext = _viewModel = viewModel;
		BackgroundColor = Colors.White;

		_botaoDesconto = CriarBotaoPreto("CarrinhoBtnVisualizarDesconto", 150, viewModel.VisualizarDescontoCommand);
		_botaoDesconto.VerticalOptions = LayoutOptions.End;
		_botaoDesconto.Margin = new Thickness(Px(10), 0, Px(10), Px(6));
		_rolagemGrade = new ScrollView
		{
			Orientation = ScrollOrientation.Horizontal,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
			HorizontalOptions = LayoutOptions.Start,
			VerticalOptions = LayoutOptions.End,
			Margin = new Thickness(Px(30), Px(4), 0, Px(6)),
			Content = _grade,
		};
		_painel = CriarPainelFiltros();

		var tela = new Grid { RowDefinitions = [new(Px(45)), new(Px(234)), new(Px(50)), new(GridLength.Auto), new(GridLength.Star)] };
		tela.Add(CriarBarra());
		tela.Add(CriarLista(), 0, 1);
		tela.Add(CriarAcoes(), 0, 2);
		tela.Add(CriarTotais(), 0, 3);
		tela.Add(CriarItens(), 0, 4);
		foreach (var porCima in new View[] { _painel, new InformacoesPedidoView(viewModel), new EsperaView { BindingContext = viewModel.Espera } })
		{
			Grid.SetRowSpan(porCima, 5);
			tela.Add(porCima);
		}
		Content = tela;

		viewModel.PropertyChanged += AoMudarEstado;
		MostrarGrade();
	}

	private static double Px(double medida) => Math.Round(medida * EscalaTela.Fator, 1);

	private static string T(string chave) => Traducao.Instancia[chave];

	private void AoMudarEstado(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(PedidoViewModel.ItemSelecionado):
				MostrarGrade();
				break;
			case nameof(PedidoViewModel.PainelFiltrosAberto):
				_painel.IsVisible = _viewModel.PainelFiltrosAberto;
				break;
		}
	}

	// ------------------------------------------------------------------ Barra de filtros

	private Grid CriarBarra()
	{
		var barra = new Grid { BackgroundColor = CorBarra };
		foreach (var largura in new double[] { 152, 152, 152, 158, 121, 145 })
			barra.ColumnDefinitions.Add(new ColumnDefinition(Px(largura)));
		barra.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

		var representante = CriarBotaoFiltro(150, 33, 13, null);
		representante.Texto = T("PedidoTela_PedidoVC_Representante");
		representante.IsEnabled = false;
		var vendedor = CriarBotaoFiltro(150, 33, 13, _viewModel.AbrirVendedorCommand, nameof(PedidoViewModel.TituloVendedor));
		vendedor.IsEnabled = _viewModel.VendedorHabilitado;
		var grupo = CriarBotaoFiltro(150, 33, 13, _viewModel.AbrirGrupoCommand, nameof(PedidoViewModel.TituloGrupo));
		var cliente = CriarBotaoFiltro(150, 33, 13, _viewModel.AbrirClienteCommand, nameof(PedidoViewModel.TituloCliente));
		var criticados = CriarBotaoFiltro(113, 33, 11, _viewModel.BuscarCriticadosCommand);
		criticados.Texto = T("PedidoBtnBuscarCriticados");
		criticados.Negrito = false;
		criticados.Padding = new Thickness(Px(16), 0);
		BotaoFiltro[] botoes = [representante, vendedor, grupo, cliente, criticados];
		for (var i = 0; i < botoes.Length; i++)
		{
			botoes[i].Margin = new Thickness(0, 0, 0, Px(2));
			barra.Add(botoes[i], i);
		}

		var filtros = CriarBotaoFiltro(142, 30, 13, _viewModel.AbrirPainelFiltrosCommand);
		filtros.Texto = T("PedidoTela_PEVC_Filtros");
		filtros.Margin = new Thickness(0, Px(3), 0, 0);
		barra.Add(filtros, 5);

		var ativo = new Image
		{
			Source = "sem_grade.png",
			WidthRequest = Px(26),
			HeightRequest = Px(26),
			Margin = new Thickness(Px(10), Px(3), 0, 0),
			HorizontalOptions = LayoutOptions.Start,
			VerticalOptions = LayoutOptions.Center,
			InputTransparent = true,
		};
		ativo.SetBinding(IsVisibleProperty, new Binding(nameof(PedidoViewModel.FiltroAtivo)));
		barra.Add(ativo, 5);

		var consultar = CriarBotaoFiltro(142, 30, 13, _viewModel.ConsultarCommand);
		consultar.Texto = T("PedidoTela_PEVC_Consultar");
		consultar.Margin = new Thickness(0, Px(3), 0, 0);
		barra.Add(consultar, 6);
		return barra;
	}

	private static BotaoFiltro CriarBotaoFiltro(double largura, double altura, double fonte, ICommand? comando, string? campoTexto = null)
	{
		var botao = new BotaoFiltro
		{
			WidthRequest = Px(largura),
			HeightRequest = Px(altura),
			Fonte = Px(fonte),
			Comando = comando,
			HorizontalOptions = LayoutOptions.Start,
			VerticalOptions = LayoutOptions.Center,
		};
		if (campoTexto is not null)
			botao.SetBinding(BotaoFiltro.TextoProperty, new Binding(campoTexto));
		return botao;
	}

	// ------------------------------------------------------------------ Listas

	private static Grid CriarColunas(Coluna[] colunas, params double[] antes)
	{
		var grade = new Grid { ColumnSpacing = 0 };
		foreach (var peso in antes.Concat(colunas.Select(c => c.Peso)))
			grade.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(peso, GridUnitType.Star)));
		return grade;
	}

	private static RotuloAjustavel CriarTitulo(string chave, double fonte, bool ultima) => new()
	{
		Text = T(chave),
		FontSize = Px(fonte),
		FontAttributes = FontAttributes.Bold,
		TextColor = Colors.White,
		BackgroundColor = CorTitulo,
		MaxLines = 2,
		LineBreakMode = LineBreakMode.TailTruncation,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
		Margin = new Thickness(0, 0, ultima ? 0 : 1, 0),
	};

	private static void PreencherTitulos(Grid cabecalho, Coluna[] colunas, int primeira)
	{
		for (var i = 0; i < colunas.Length; i++)
			cabecalho.Add(CriarTitulo(colunas[i].Chave, colunas[i].FonteTitulo, i == colunas.Length - 1), i + primeira);
	}

	private static void PreencherLinha(Grid linha, Coluna[] colunas, int primeira, Thickness margem)
	{
		for (var i = 0; i < colunas.Length; i++)
		{
			var coluna = colunas[i];
			var texto = new RotuloAjustavel
			{
				FontSize = Px(coluna.Fonte),
				TextColor = Colors.Black,
				MaxLines = coluna.Linhas,
				LineBreakMode = LineBreakMode.TailTruncation,
				HorizontalTextAlignment = TextAlignment.Center,
				VerticalTextAlignment = coluna.NoTopo ? TextAlignment.Start : TextAlignment.Center,
				Margin = new Thickness(margem.Left + Px(coluna.Folga), margem.Top, margem.Right + Px(coluna.Folga), margem.Bottom),
			};
			texto.SetBinding(Label.TextProperty, new Binding(coluna.Campo, stringFormat: coluna.Formato));
			linha.Add(texto, i + primeira);
		}
	}

	private static void AoTocar(View view, Action acao)
	{
		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) => acao();
		view.GestureRecognizers.Add(toque);
	}

	private static Grid CriarMarca(string campo, Action tocar)
	{
		var marca = new Image { WidthRequest = Px(22), HeightRequest = Px(22), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		marca.SetBinding(Image.SourceProperty, new Binding(campo, converter: Marca, converterParameter: "atendimento_uncheck.png,atendimento_check.png"));
		// A celula inteira responde, e nao so o desenho.
		var area = new Grid { BackgroundColor = Colors.Transparent, Children = { marca } };
		AoTocar(area, tocar);
		return area;
	}

	private Grid CriarLista()
	{
		var cabecalho = CriarColunas(ColunasPedido, 35, 33);
		var todos = CriarMarca(nameof(PedidoViewModel.TodosMarcados), () => _viewModel.MarcarTodosCommand.Execute(null));
		todos.BackgroundColor = CorTitulo;
		todos.Margin = new Thickness(0, 0, 1, 0);
		cabecalho.Add(todos);
		cabecalho.Add(CriarTitulo("PedidoTela_Info", 14, false), 1);
		PreencherTitulos(cabecalho, ColunasPedido, 2);
		cabecalho.Margin = new Thickness(0, Px(1), 0, 0);

		var lista = CriarColecao(nameof(PedidoViewModel.Pedidos), CriarLinhaPedido);
		var area = new Grid { RowDefinitions = [new(Px(30)), new(GridLength.Star)] };
		area.Add(cabecalho);
		area.Add(lista, 0, 1);
		return area;
	}

	private static CollectionView CriarColecao(string campo, Func<Grid> criarLinha)
	{
		var lista = new CollectionView
		{
			SelectionMode = SelectionMode.None,
			ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem,
			ItemTemplate = new DataTemplate(criarLinha),
		};
		lista.SetBinding(ItemsView.ItemsSourceProperty, new Binding(campo));
		return lista;
	}

	private Grid CriarLinhaPedido()
	{
		var linha = CriarColunas(ColunasPedido, 35, 33);
		linha.HeightRequest = Px(50);
		linha.SetBinding(BackgroundColorProperty, new Binding(nameof(Pedido.CorLinha)));
		linha.Add(CriarMarca(nameof(Pedido.Marcado), () => _viewModel.MarcarPedidoCommand.Execute(linha.BindingContext)));

		var info = new Label
		{
			Text = "ⓘ",
			FontSize = Px(22),
			TextColor = CorTotais,
			HorizontalTextAlignment = TextAlignment.Center,
			VerticalTextAlignment = TextAlignment.Center,
		};
		AoTocar(info, () => _viewModel.AbrirInformacoesCommand.Execute(linha.BindingContext));
		linha.Add(info, 1);

		PreencherLinha(linha, ColunasPedido, 2, new Thickness(0, Px(4), 0, Px(9)));
		AoTocar(linha, () => _viewModel.TocarPedidoCommand.Execute(linha.BindingContext));
		return linha;
	}

	private Grid CriarLinhaItem()
	{
		var linha = CriarColunas(ColunasItem);
		linha.HeightRequest = Px(30);
		linha.BackgroundColor = Colors.White;
		linha.Triggers.Add(new DataTrigger(typeof(Grid))
		{
			Binding = new Binding(nameof(ItemPedido.Destacado)),
			Value = true,
			Setters = { new Setter { Property = BackgroundColorProperty, Value = CorItemEscolhido } },
		});
		PreencherLinha(linha, ColunasItem, 0, Thickness.Zero);

		var separador = new BoxView { Color = Color.FromArgb("#C8C7CC"), HeightRequest = 0.5, VerticalOptions = LayoutOptions.End, InputTransparent = true };
		Grid.SetColumnSpan(separador, ColunasItem.Length);
		linha.Add(separador);
		AoTocar(linha, () => _viewModel.TocarItemCommand.Execute(linha.BindingContext));
		return linha;
	}

	private Grid CriarItens()
	{
		var cabecalho = CriarColunas(ColunasItem);
		cabecalho.BackgroundColor = CorBarra;
		PreencherTitulos(cabecalho, ColunasItem, 0);

		var lista = CriarColecao(nameof(PedidoViewModel.Itens), CriarLinhaItem);
		lista.Header = new BoxView { Color = Colors.Transparent, HeightRequest = EspacoAntesDosItens };

		_foto = new FotoProduto { MaiorLado = 400, HeightRequest = Px(72), VerticalOptions = LayoutOptions.End, Margin = new Thickness(0, Px(4)) };
		_foto.SetBinding(FotoProduto.CodigoProperty, new Binding($"{nameof(PedidoViewModel.ItemSelecionado)}.{nameof(ItemPedido.CodProdutoFoto)}"));

		var rodape = new Grid
		{
			HeightRequest = Px(80),
			ColumnDefinitions = [new(GridLength.Auto), new(new GridLength(623, GridUnitType.Star)), new(new GridLength(40, GridUnitType.Star)), new(new GridLength(361, GridUnitType.Star))],
		};
		rodape.Add(_botaoDesconto);
		rodape.Add(_rolagemGrade, 1);
		rodape.Add(_foto, 3);

		var area = new Grid { RowDefinitions = [new(Px(30)), new(GridLength.Star), new(GridLength.Auto)] };
		area.Add(cabecalho);
		area.Add(lista, 0, 1);
		area.Add(rodape, 0, 2);
		return area;
	}

	/// <summary>Tamanhos do item escolhido; cliente de outro pais ve tambem o tamanho brasileiro, com BR e EX na frente.</summary>
	private void MostrarGrade()
	{
		_grade.Clear();
		_grade.ColumnDefinitions.Clear();
		_grade.RowDefinitions.Clear();
		var tamanhos = _viewModel.ItemSelecionado?.Grade ?? [];
		if (_foto is not null)
			_foto.IsVisible = _viewModel.ItemSelecionado is not null;
		_botaoDesconto.IsVisible = _rolagemGrade.IsVisible = tamanhos.Count > 0;
		if (tamanhos.Count == 0)
			return;

		var estrangeira = tamanhos.Any(t => !string.IsNullOrEmpty(t.DescricaoOriginal));
		var titulos = estrangeira ? 2 : 1;
		for (var i = 0; i <= titulos; i++)
			_grade.RowDefinitions.Add(new RowDefinition(Px(21)));
		for (var i = 0; i <= tamanhos.Count; i++)
			_grade.ColumnDefinitions.Add(new ColumnDefinition(Px(31.5)));

		_grade.Add(CriarCelula("BR", titulo: true, negrito: false));
		if (estrangeira)
			_grade.Add(CriarCelula("EX", titulo: true, negrito: false), 0, 1);
		for (var i = 0; i < tamanhos.Count; i++)
		{
			if (estrangeira)
				_grade.Add(CriarCelula(tamanhos[i].DescricaoOriginal, titulo: true, negrito: false), i + 1);
			_grade.Add(CriarCelula(tamanhos[i].Descricao, titulo: true, negrito: true), i + 1, titulos - 1);
			_grade.Add(CriarCelula(tamanhos[i].Qtd == 0 ? string.Empty : tamanhos[i].Qtd.ToString(), titulo: false, negrito: true), i + 1, titulos);
		}

		// O ScrollView nao encolhe sozinho quando a grade diminui.
		_rolagemGrade.MaximumWidthRequest = (Px(31.5) + 1) * (tamanhos.Count + 1);
	}

	private static RotuloAjustavel CriarCelula(string? texto, bool titulo, bool negrito) => new()
	{
		Text = texto,
		FontSize = Px(14),
		FontAttributes = negrito ? FontAttributes.Bold : FontAttributes.None,
		TextColor = titulo ? Colors.White : Colors.DarkGray,
		BackgroundColor = titulo ? CorTitulo : Colors.Transparent,
		MaxLines = 1,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
	};

	// ------------------------------------------------------------------ Botoes e totais

	private static Button CriarBotaoPreto(string chave, double largura, ICommand comando) => new()
	{
		Text = T(chave),
		Command = comando,
		WidthRequest = Px(largura),
		HeightRequest = Px(38),
		FontSize = Px(11),
		FontFamily = "RobotoRegular",
		BackgroundColor = Colors.Black,
		TextColor = Colors.White,
		CornerRadius = 0,
		Padding = new Thickness(Px(12), 0),
		LineBreakMode = LineBreakMode.WordWrap,
		MinimumHeightRequest = 0,
	};

	/// <summary>Encostados a direita, na ordem em que o PegadaMV os mostra.</summary>
	private Grid CriarAcoes()
	{
		(string Chave, double Largura, ICommand Comando, string Visivel)[] acoes =
		[
			("PedidoBtnEnviarExcelEmail", 170, _viewModel.EnviarPlanilhaCommand, nameof(AcoesPedido.Excel)),
			("PedidoTela_Global_EnviarPEmail", 140, _viewModel.EnviarEmailCommand, nameof(AcoesPedido.Email)),
			("PedidoTela_Global_Copia", 130, _viewModel.CopiarCommand, nameof(AcoesPedido.Copiar)),
			("PedidoTela_Global_Imprimir", 130, _viewModel.ImprimirCommand, nameof(AcoesPedido.Imprimir)),
			("PedidoTela_Global_VerCritica", 130, _viewModel.VerCriticaCommand, nameof(AcoesPedido.VerCritica)),
			("PedidoTela_Global_Editar", 130, _viewModel.EditarCommand, nameof(AcoesPedido.Editar)),
		];

		var botoes = new HorizontalStackLayout { Spacing = Px(8), Padding = new Thickness(Px(10), Px(5)), HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center };
		foreach (var acao in acoes)
		{
			var botao = CriarBotaoPreto(acao.Chave, acao.Largura, acao.Comando);
			botao.SetBinding(IsVisibleProperty, new Binding($"{nameof(PedidoViewModel.Acoes)}.{acao.Visivel}"));
			botoes.Add(botao);
		}
		return new Grid { BackgroundColor = Color.FromArgb("#F2F2F2"), Children = { botoes } };
	}

	private Grid CriarTotais()
	{
		var totais = new Grid { BackgroundColor = CorTotais, RowDefinitions = [new(Px(35)), new(GridLength.Auto)] };
		foreach (var largura in new double[] { 4, 110, 8, 144, 8, 129, 110, 78, 99 })
			totais.ColumnDefinitions.Add(new ColumnDefinition(Px(largura)));
		totais.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

		Label Texto(string? texto, string? campo, int coluna, int linha, int colunas, double recuo = 0, bool soFiltrado = false)
		{
			var rotulo = new RotuloAjustavel
			{
				Text = texto,
				FontSize = Px(16),
				FontAttributes = FontAttributes.Bold,
				TextColor = Colors.White,
				MaxLines = 1,
				HeightRequest = linha == 0 ? -1 : Px(30),
				VerticalTextAlignment = TextAlignment.Center,
				Margin = new Thickness(Px(recuo), 0, 0, 0),
			};
			if (campo is not null)
				rotulo.SetBinding(Label.TextProperty, new Binding($"{nameof(PedidoViewModel.Totais)}.{campo}"));
			if (soFiltrado)
				rotulo.SetBinding(IsVisibleProperty, new Binding(nameof(PedidoViewModel.TotaisFiltradosVisiveis)));
			Grid.SetColumnSpan(rotulo, colunas);
			totais.Add(rotulo, coluna, linha);
			return rotulo;
		}

		// Com a segunda linha, os valores da primeira recuam para alinhar com ela.
		void Recuar(Label rotulo, double recuo) => rotulo.Triggers.Add(new DataTrigger(typeof(RotuloAjustavel))
		{
			Binding = new Binding(nameof(PedidoViewModel.TotaisFiltradosVisiveis)),
			Value = true,
			Setters = { new Setter { Property = MarginProperty, Value = new Thickness(Px(recuo), 0, 0, 0) } },
		});

		Texto(T("PedidoTela_PedidoVC_QtdPedidos"), null, 1, 0, 2);
		Texto(null, nameof(TotaisPedidos.Pedidos), 3, 0, 1);
		Texto(T("PedidoTela_PedidoVC_QtdTotalItens"), null, 5, 0, 1);
		Recuar(Texto(null, nameof(TotaisPedidos.QtdTexto), 6, 0, 2), 73);
		Texto(T("PedidoTela_PedidoVC_ValorTotal"), null, 8, 0, 1);
		Recuar(Texto(null, nameof(TotaisPedidos.ValorTexto), 9, 0, 1), 105);

		Texto(T("PedidoTela_PedidoVC_QtdTotalItensFiltrados"), null, 5, 1, 2, soFiltrado: true);
		Texto(null, nameof(TotaisPedidos.QtdFiltrada), 6, 1, 2, 70, true);
		Texto(T("PedidoTela_PedidoVC_ValorTotalItensFiltrados"), null, 8, 1, 2, soFiltrado: true);
		Texto(null, nameof(TotaisPedidos.ValorFiltradoTexto), 9, 1, 1, 105, true);
		return totais;
	}

	// ------------------------------------------------------------------ Painel "+ Filtros"

	private Grid CriarPainelFiltros()
	{
		var campos = new AbsoluteLayout();
		void Colocar(View view, double x, double y, double largura, double altura)
		{
			AbsoluteLayout.SetLayoutBounds(view, new Rect(Px(x), Px(y), Px(largura), Px(altura)));
			campos.Add(view);
		}

		Label Rotulo(string chave, double fonte, TextAlignment alinhamento) => new()
		{
			Text = T(chave),
			FontSize = Px(fonte),
			FontAttributes = FontAttributes.Bold,
			TextColor = Colors.Black,
			HorizontalTextAlignment = alinhamento,
			VerticalTextAlignment = TextAlignment.Center,
		};

		Colocar(Rotulo("PedidoTela_PEVC_FiltrosTitle", 17, TextAlignment.Center), 0, 11, 380, 24);

		FiltroPeriodo[] periodos = [_viewModel.Emissao, _viewModel.Entrega, _viewModel.Cadastro];
		for (var i = 0; i < periodos.Length; i++)
		{
			var periodo = periodos[i];
			var y = 32 + i * 32;
			Colocar(Rotulo(periodo.ChaveTitulo, 13, TextAlignment.Start), 33, y, 64, 28);
			Colocar(Rotulo("PedidoTela_TituloVC_lblA", 13, TextAlignment.Center), 215, y, 16, 28);
			Colocar(CriarBotaoData(periodo, fim: false), 99, y, 116, 28);
			Colocar(CriarBotaoData(periodo, fim: true), 231, y, 116, 28);
		}

		FiltroMultiplo[] filtros = [_viewModel.Situacao, _viewModel.Tipo, .. _viewModel.Niveis.Select(n => n.Filtro)];
		double[] alturas = [129, 172, 215, 259, 302, 345, 388];
		for (var i = 0; i < filtros.Length; i++)
		{
			var filtro = filtros[i];
			Colocar(new BoxView { Color = Color.FromArgb(filtro == _viewModel.Tipo ? "#E6E6E6" : "#EFEFF4") }, 33, alturas[i], 314, 35);
			var botao = new BotaoFiltro { Fonte = Px(12), Comando = _viewModel.AbrirFiltroCommand, Parametro = filtro, BindingContext = filtro };
			botao.SetBinding(BotaoFiltro.TextoProperty, new Binding(nameof(FiltroMultiplo.Titulo)));
			Colocar(botao, 33, alturas[i], 274, 35);
			var limpar = new Image { Source = "delete_filter.png", Aspect = Aspect.AspectFit };
			AoTocar(limpar, filtro.Limpar);
			Colocar(limpar, 314, alturas[i] + 4, 27, 27);
		}

		(string Chave, string Campo, double Y)[] textos =
		[
			("PedidoTela_FiltroPedido_ordemCompra", nameof(PedidoViewModel.OrdemCompra), 432),
			("PedidoTela_TituloVC_notaFiscal", nameof(PedidoViewModel.NotaFiscal), 465),
			("PedidoTela_PDFNotaFiscalVC_Numero", nameof(PedidoViewModel.Numero), 498),
			("PedidoTela_CadasClientes_Referencias", nameof(PedidoViewModel.Referencia), 532),
		];
		foreach (var texto in textos)
		{
			var campo = new Entry
			{
				Placeholder = T(texto.Chave),
				FontSize = Px(14),
				TextColor = Colors.Black,
				PlaceholderColor = Color.FromArgb("#B4B4B8"),
				BackgroundColor = Colors.White,
				MinimumHeightRequest = 0,
				IsTextPredictionEnabled = false,
				IsSpellCheckEnabled = false,
			};
			campo.SetBinding(Entry.TextProperty, new Binding(texto.Campo));
			Colocar(campo, 33, texto.Y, 314, 30);
		}

		Colocar(new BotaoFiltro { Texto = T("PedidoTela_PEVC_Consultar"), Fonte = Px(13), Comando = _viewModel.ConsultarCommand }, 34, 565, 153, 30);
		Colocar(new BotaoFiltro { Texto = T("PedidoTela_Global_Limpar"), Fonte = Px(13), Comando = _viewModel.LimparFiltrosCommand }, 195, 565, 153, 30);

		var painel = new Grid
		{
			IsVisible = false,
			WidthRequest = Px(380),
			HorizontalOptions = LayoutOptions.End,
			BackgroundColor = Color.FromArgb("#D3D3D3"),
			IsClippedToBounds = true,
			Children =
			{
				new Border
				{
					Stroke = Colors.White,
					StrokeThickness = 4,
					StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 5 },
					Margin = new Thickness(Px(8), Px(-8), Px(8), Px(9)),
					InputTransparent = true,
				},
				campos,
			},
		};
		// Os toques no painel nao passam para a tela; deslizar para cima fecha.
		AoTocar(painel, () => { });
		painel.GestureRecognizers.Add(new SwipeGestureRecognizer { Direction = SwipeDirection.Up, Command = _viewModel.FecharPainelFiltrosCommand });
		return painel;
	}

	private static BotaoFiltro CriarBotaoData(FiltroPeriodo periodo, bool fim)
	{
		var botao = new BotaoFiltro { Fonte = Px(12), BindingContext = periodo };
		botao.SetBinding(BotaoFiltro.TextoProperty, new Binding(fim ? nameof(FiltroPeriodo.TextoFim) : nameof(FiltroPeriodo.TextoInicio)));
		botao.Comando = new Command(async () => await (fim
			? CalendarioPage.AbrirAsync(botao, periodo.Fim, periodo.Inicio, periodo.DefinirFim)
			: CalendarioPage.AbrirAsync(botao, periodo.Inicio, null, periodo.DefinirInicio)));
		return botao;
	}
}
