using System.Windows.Input;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

/// <summary>Negocio > Notas. Como no PegadaMV, so as larguras acompanham a tela; letras e alturas sao as mesmas em todo iPad.</summary>
public class NotasView : ContentView
{
	/// <summary>Espaco que o iOS deixa entre o cabecalho e a primeira linha no PegadaMV.</summary>
	private const double EspacoAntesDaLista = 22;

	private static readonly Color CorCabecalho = Color.FromArgb("#808080");

	private sealed record Coluna(string Chave, double Peso, string Campo, string? Formato = null, TextAlignment Alinhamento = TextAlignment.Center);

	private static readonly Coluna[] Colunas =
	[
		new("NotasHeaderDataEmissao", 104, nameof(NotaFiscal.DataEmissao), "{0:dd/MM/yyyy}"),
		new("NotasHeaderEmpresa", 73, nameof(NotaFiscal.CodEmpresa)),
		new("PedidoTela_PDFNotaFiscalVC_Numero", 90, nameof(NotaFiscal.NumeroNF)),
		new("NotasHeaderSerie", 67, nameof(NotaFiscal.SerieNF)),
		new("NotasHeaderFilial", 90, nameof(NotaFiscal.CodFilial)),
		new("PedidoTela_PedidoVC_Cliente", 334, nameof(NotaFiscal.Cliente)),
		new("NegocioTitulosBtnSituacao", 126, nameof(NotaFiscal.Situacao)),
		new("NotasHeaderValor", 83, nameof(NotaFiscal.ValorTotalTexto), Alinhamento: TextAlignment.End),
		new("NotasHeaderQtd", 58, nameof(NotaFiscal.QtdTotal)),
	];

	public NotasView(NotasViewModel viewModel)
	{
		BindingContext = ViewModel = viewModel;
		BackgroundColor = Colors.White;

		var tela = new Grid { RowDefinitions = [new(60), new(30), new(GridLength.Star), new(67)] };
		tela.Add(CriarFiltros());
		tela.Add(CriarCabecalho(), 0, 1);
		tela.Add(CriarLista(), 0, 2);
		tela.Add(CriarTotais(), 0, 3);
		var espera = new EsperaView { BindingContext = viewModel.Espera };
		Grid.SetRowSpan(espera, 4);
		tela.Add(espera);
		Content = tela;
	}

	public NotasViewModel ViewModel { get; }

	private static string T(string chave) => Traducao.Instancia[chave];

	private static Grid CriarGrade(params double[] pesos)
	{
		var grade = new Grid();
		foreach (var peso in pesos)
			grade.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(peso, GridUnitType.Star)));
		return grade;
	}

	/// <summary>Coloca na altura <paramref name="y"/> da faixa.</summary>
	private static void Colocar(Grid grade, View view, int coluna, double y, double altura)
	{
		view.VerticalOptions = LayoutOptions.Start;
		view.HeightRequest = altura;
		view.Margin = new Thickness(0, y, 0, 0);
		grade.Add(view, coluna);
	}

	/// <summary>
	/// Faixa sobre a grade toda, com outras colunas de mesma soma: o MAUI corta o texto que ocupa mais de uma coluna estreita.
	/// </summary>
	private static Grid CriarFaixa(Grid grade, params double[] pesos)
	{
		var faixa = CriarGrade(pesos);
		faixa.InputTransparent = true;
		Grid.SetColumnSpan(faixa, grade.ColumnDefinitions.Count);
		grade.Add(faixa);
		return faixa;
	}

	// ------------------------------------------------------------------ Filtros

	private Grid CriarFiltros()
	{
		var filtros = CriarGrade(3, 104, 1, 101, 6, 124, 3, 82, 9, 82, 4, 116, 3, 103, 6, 108, 8, 156, 6);
		filtros.BackgroundColor = Color.FromArgb("#D0D0D0");

		void Combo(string chave, ICommand comando, string campo, int coluna)
		{
			var combo = new BotaoCombo(T(chave), comando, fator: 1);
			combo.SetBinding(BotaoCombo.ValorProperty, new Binding($"{campo}.{nameof(OpcaoFiltro.Descricao)}"));
			Colocar(filtros, combo, coluna, 24, 31);
		}

		void Campo(string chave, string campo, int coluna)
		{
			Colocar(filtros, CriarRotulo(chave, TextAlignment.Start), coluna, 5, 21);
			var entrada = new Entry
			{
				FontSize = 14,
				TextColor = Colors.Black,
				BackgroundColor = Colors.White,
				MinimumHeightRequest = 0,
				IsTextPredictionEnabled = false,
				IsSpellCheckEnabled = false,
			};
			entrada.SetBinding(Entry.TextProperty, new Binding(campo));
			Colocar(filtros, entrada, coluna, 24, 31);
		}

		Combo("PedidoTela_PedidoVC_Vendedor", ViewModel.AbrirVendedorCommand, nameof(NotasViewModel.Vendedor), 1);
		Combo("PedidoTela_PedidoVC_Grupo", ViewModel.AbrirGrupoCommand, nameof(NotasViewModel.Grupo), 3);
		Combo("PedidoTela_PedidoVC_Cliente", ViewModel.AbrirClienteCommand, nameof(NotasViewModel.Cliente), 5);

		Colocar(CriarFaixa(filtros, 342, 173, 510), CriarRotulo(ViewModel.Emissao.ChaveTitulo, TextAlignment.Center), 1, 5, 21);
		Colocar(filtros, CriarBotaoData(ViewModel.Emissao, fim: false), 7, 26, 31);
		Colocar(filtros, CriarRotulo("PedidoTela_TituloVC_lblA", TextAlignment.Center), 8, 35, 20);
		Colocar(filtros, CriarBotaoData(ViewModel.Emissao, fim: true), 9, 24, 31);

		Combo("PedidoTela_PedidoVC_Situacao", ViewModel.AbrirSituacaoCommand, nameof(NotasViewModel.Situacao), 11);
		Campo("NegocioPedidoEntryPedido", nameof(NotasViewModel.NumeroPedido), 13);
		Campo("PedidoTela_PDFNotaFiscalVC_Numero", nameof(NotasViewModel.NumeroNota), 15);
		Colocar(filtros, CriarBotao("PedidoTela_PEVC_Consultar", ViewModel.ConsultarCommand), 17, 24, 28);
		return filtros;
	}

	private static Label CriarRotulo(string chave, TextAlignment alinhamento) => new()
	{
		Text = T(chave),
		FontSize = 13,
		FontAttributes = FontAttributes.Bold,
		TextColor = Colors.Black,
		LineBreakMode = LineBreakMode.NoWrap,
		HorizontalTextAlignment = alinhamento,
		VerticalTextAlignment = TextAlignment.Center,
	};

	private static Button CriarBotao(string chave, ICommand comando) => new()
	{
		Text = T(chave),
		Command = comando,
		BackgroundColor = Colors.White,
		BorderColor = Color.FromArgb("#C7C7C7"),
		BorderWidth = 1,
		CornerRadius = 5,
		TextColor = Color.FromArgb("#555555"),
		FontSize = 15,
		FontAttributes = FontAttributes.Bold,
		Padding = 0,
		MinimumHeightRequest = 0,
	};

	private static BotaoCombo CriarBotaoData(FiltroPeriodo periodo, bool fim)
	{
		BotaoCombo? botao = null;
		var abrir = new Command(async () => await (fim
			? CalendarioPage.AbrirAsync(botao!, periodo.Fim, periodo.Inicio, periodo.DefinirFim)
			: CalendarioPage.AbrirAsync(botao!, periodo.Inicio, null, periodo.DefinirInicio)));
		botao = new BotaoCombo(T(fim ? "PedidoTela_TituloVC_BtnFim" : "PedidoTela_TituloVC_BtnInicio"), abrir, fator: 1) { BindingContext = periodo };
		botao.SetBinding(BotaoCombo.ValorProperty, new Binding(fim ? nameof(FiltroPeriodo.Fim) : nameof(FiltroPeriodo.Inicio), stringFormat: "{0:dd/MM/yyyy}"));
		return botao;
	}

	// ------------------------------------------------------------------ Lista

	private static Grid CriarCabecalho()
	{
		var cabecalho = CriarGrade(Colunas.Select(c => c.Peso).ToArray());
		cabecalho.BackgroundColor = Color.FromArgb("#CCCCCC");
		for (var i = 0; i < Colunas.Length; i++)
			cabecalho.Add(new Label
			{
				Text = T(Colunas[i].Chave),
				FontSize = 14,
				FontAttributes = FontAttributes.Bold,
				TextColor = Colors.White,
				BackgroundColor = CorCabecalho,
				LineBreakMode = LineBreakMode.TailTruncation,
				HorizontalTextAlignment = TextAlignment.Center,
				VerticalTextAlignment = TextAlignment.Center,
				Margin = new Thickness(0, 0, i == Colunas.Length - 1 ? 2 : 1, 0),
			}, i);
		return cabecalho;
	}

	private CollectionView CriarLista()
	{
		var lista = new CollectionView
		{
			SelectionMode = SelectionMode.None,
			ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem,
			ItemTemplate = new DataTemplate(CriarLinha),
			Header = new BoxView { Color = Colors.Transparent, HeightRequest = EspacoAntesDaLista },
		};
		lista.SetBinding(ItemsView.ItemsSourceProperty, new Binding(nameof(NotasViewModel.Notas)));
		return lista;
	}

	private Grid CriarLinha()
	{
		var linha = CriarGrade(Colunas.Select(c => c.Peso).ToArray());
		linha.HeightRequest = 36;
		linha.SetBinding(BackgroundColorProperty, new Binding(nameof(NotaFiscal.CorLinha)));

		for (var i = 0; i < Colunas.Length; i++)
		{
			var texto = new Label
			{
				FontSize = 14,
				TextColor = Colors.Black,
				LineBreakMode = LineBreakMode.TailTruncation,
				HorizontalTextAlignment = Colunas[i].Alinhamento,
				VerticalTextAlignment = TextAlignment.Center,
				Margin = new Thickness(0, 0, 1, 1),
			};
			texto.SetBinding(Label.TextProperty, new Binding(Colunas[i].Campo, stringFormat: Colunas[i].Formato));
			linha.Add(texto, i);
		}

		var separador = new BoxView { Color = Color.FromArgb("#C8C7CC"), HeightRequest = 0.5, VerticalOptions = LayoutOptions.End, Margin = new Thickness(16, 0, 0, 0), InputTransparent = true };
		Grid.SetColumnSpan(separador, Colunas.Length);
		linha.Add(separador);

		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) => ViewModel.TocarCommand.Execute(linha.BindingContext);
		linha.GestureRecognizers.Add(toque);
		return linha;
	}

	// ------------------------------------------------------------------ Totais

	private Grid CriarTotais()
	{
		var totais = CriarGrade(55, 101, 8, 101, 760);
		totais.BackgroundColor = Color.FromArgb("#7F7F7F");
		Colocar(totais, CriarBotao("NotasBtnVerTitulos", ViewModel.VerTitulosCommand), 1, 19, 30);
		Colocar(totais, CriarBotao("PedidoTela_Global_Imprimir", ViewModel.ImprimirCommand), 3, 19, 30);

		static Label Texto(Grid faixa, TextAlignment alinhamento, int coluna, double y)
		{
			var texto = new Label
			{
				FontSize = 14,
				FontAttributes = FontAttributes.Bold,
				TextColor = Colors.White,
				LineBreakMode = LineBreakMode.TailTruncation,
				HorizontalTextAlignment = alinhamento,
				VerticalTextAlignment = TextAlignment.Center,
			};
			Colocar(faixa, texto, coluna, y, 21);
			return texto;
		}

		static void Valor(Label texto, string campo) => texto.SetBinding(Label.TextProperty, new Binding($"{nameof(NotasViewModel.Totais)}.{campo}"));

		var somas = CriarFaixa(totais, 483, 124, 3, 103, 17, 125, 3, 155, 12);
		Texto(somas, TextAlignment.End, 1, 10).Text = T("NotasFooterQtdTotal");
		Valor(Texto(somas, TextAlignment.Start, 3, 10), nameof(TotaisNotas.Quantidade));
		Texto(somas, TextAlignment.End, 5, 10).Text = T("TitulosFooterValorTotal");
		Valor(Texto(somas, TextAlignment.Start, 7, 10), nameof(TotaisNotas.ValorTexto));

		var encontradas = CriarFaixa(totais, 775, 60, 4, 153, 33);
		Valor(Texto(encontradas, TextAlignment.End, 1, 38), nameof(TotaisNotas.Notas));
		Texto(encontradas, TextAlignment.Start, 3, 38).Text = T("NotasLblEncontradas");
		return totais;
	}
}
