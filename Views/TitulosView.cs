using System.Windows.Input;
using PegadaMVM.Behaviors;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

/// <summary>Negocio > Titulos. Medidas da tela do PegadaMV, desenhada para 1024 de largura; as linhas da lista nao crescem.</summary>
public class TitulosView : ContentView
{
	/// <summary>Espaco que o iOS deixa entre o cabecalho e a primeira linha no PegadaMV.</summary>
	private const double EspacoAntesDaLista = 22;

	private static readonly Color CorTotais = Color.FromArgb("#AAAAAA");

	private sealed record Coluna(string Chave, double Peso, string Campo, double FonteTitulo = 14, double Vao = 1, string? Formato = null, string? CampoCor = null, bool Quebra = false);

	private static readonly Coluna[] Colunas =
	[
		new("TitulosHeaderNumero", 82, nameof(Titulo.NumeroTitulo), Vao: 2),
		new("CarrinhoHeaderTipo", 53, nameof(Titulo.Tipo), Vao: 2),
		new("TitulosHeaderRazaoSocial", 173, nameof(Titulo.Cliente), Quebra: true),
		new("CarrinhoHeaderSituacao", 81, nameof(Titulo.Situacao)),
		new("TitulosHeaderDtEmissao", 81, nameof(Titulo.DataEmissao), FonteTitulo: 13, Formato: "{0:dd/MM/yyyy}"),
		new("TitulosHeaderDtVenc", 81, nameof(Titulo.DataVencimento), Formato: "{0:dd/MM/yyyy}"),
		new("TitulosHeaderDtPagto", 81, nameof(Titulo.DataPagamento), Formato: "{0:dd/MM/yyyy}"),
		new("TitulosHeaderDias", 52, nameof(Titulo.DiasTexto), Vao: 2, CampoCor: nameof(Titulo.CorDias)),
		new("TitulosHeaderValorSaldo", 73, nameof(Titulo.ValorAbertoTexto), FonteTitulo: 11),
		new("CarrinhoHeaderValorTotal", 84, nameof(Titulo.ValorTotalTexto)),
		new("TitulosHeaderNotaFiscal", 82, nameof(Titulo.NumeroNF), Vao: 2),
		new("TitulosHeaderPortador", 101, nameof(Titulo.CodPortador), Vao: 0),
	];

	public TitulosViewModel ViewModel { get; }

	public TitulosView(TitulosViewModel viewModel)
	{
		BindingContext = ViewModel = viewModel;
		BackgroundColor = Colors.White;

		var tela = new Grid { RowDefinitions = [new(Px(99)), new(Px(1)), new(Px(30)), new(Px(2)), new(GridLength.Star), new(Px(59))] };
		tela.Add(CriarFiltros());
		tela.Add(CriarCabecalho(), 0, 2);
		tela.Add(CriarLista(), 0, 4);
		tela.Add(CriarTotais(), 0, 5);
		var espera = new EsperaView { BindingContext = viewModel.Espera };
		Grid.SetRowSpan(espera, 6);
		tela.Add(espera);
		Content = tela;
	}

	private static double Px(double medida) => Math.Round(medida * EscalaTela.Fator, 1);

	private static string T(string chave) => Traducao.Instancia[chave];

	private static Grid CriarGrade(params double[] pesos)
	{
		var grade = new Grid();
		foreach (var peso in pesos)
			grade.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(peso, GridUnitType.Star)));
		return grade;
	}

	// ------------------------------------------------------------------ Filtros

	private Grid CriarFiltros()
	{
		var filtros = CriarGrade(8, 153, 82, 13, 82, 8, 142, 3, 142, 8, 142, 32, 93, 13, 95, 8);
		filtros.BackgroundColor = Color.FromArgb("#D9D9D9");

		void Colocar(View view, int coluna, double y, double altura)
		{
			view.VerticalOptions = LayoutOptions.Start;
			view.HeightRequest = Px(altura);
			view.Margin = new Thickness(0, Px(y), 0, 0);
			filtros.Add(view, coluna);
		}

		void Periodo(FiltroPeriodo periodo, double yTitulo, double yBotao, double yA)
		{
			Colocar(CriarRotulo(periodo.ChaveTitulo, TextAlignment.Start), 1, yTitulo, 21);
			Colocar(CriarBotaoData(periodo, fim: false), 2, yBotao, 31);
			Colocar(CriarRotulo("PedidoTela_TituloVC_lblA", TextAlignment.Center), 3, yA, 21);
			Colocar(CriarBotaoData(periodo, fim: true), 4, yBotao, 31);
		}

		Periodo(ViewModel.Emissao, 27, 21, 30);
		Periodo(ViewModel.Vencimento, 60, 54, 63);

		BotaoCombo Combo(string chave, ICommand comando, string campo)
		{
			var combo = new BotaoCombo(T(chave), comando);
			combo.SetBinding(BotaoCombo.ValorProperty, new Binding($"{campo}.{nameof(OpcaoFiltro.Descricao)}"));
			return combo;
		}

		Colocar(Combo("NegocioTitulosBtnVendedor", ViewModel.AbrirVendedorCommand, nameof(TitulosViewModel.Vendedor)), 6, 21, 31);
		Colocar(Combo("NegocioTitulosBtnClietne", ViewModel.AbrirClienteCommand, nameof(TitulosViewModel.Cliente)), 6, 59, 31);
		Colocar(Combo("NegocioTitulosBtnGrupo", ViewModel.AbrirGrupoCommand, nameof(TitulosViewModel.Grupo)), 8, 22, 31);
		Colocar(Combo("NegocioTitulosBtnSituacao", ViewModel.AbrirSituacaoCommand, nameof(TitulosViewModel.Situacao)), 8, 60, 31);
		Colocar(Combo("NegocioTitulosBtnTipoDocumento", ViewModel.AbrirTipoDocumentoCommand, nameof(TitulosViewModel.TipoDocumento)), 10, 22, 31);
		Colocar(Combo("NegocioTitulosBtnPortador", ViewModel.AbrirPortadorCommand, nameof(TitulosViewModel.Portador)), 10, 59, 31);

		Colocar(CriarCampo("NegociosTitulosEntrNumero", nameof(TitulosViewModel.NumeroTitulo)), 12, 28, 30);
		Colocar(CriarCampo("NegociosTitulosEntryNotaFiscal", nameof(TitulosViewModel.NotaFiscal)), 12, 64, 30);

		Colocar(new Button
		{
			Text = T("NegociosTitulosBtnConsultar"),
			Command = ViewModel.ConsultarCommand,
			BackgroundColor = Colors.White,
			BorderColor = Color.FromArgb("#C7C7C7"),
			BorderWidth = 1,
			CornerRadius = 5,
			TextColor = Color.FromArgb("#555555"),
			FontSize = Px(15),
			FontAttributes = FontAttributes.Bold,
			Padding = 0,
			MinimumHeightRequest = 0,
		}, 14, 39, 37);
		return filtros;
	}

	private static Label CriarRotulo(string chave, TextAlignment alinhamento) => new()
	{
		Text = T(chave),
		FontSize = Px(13),
		FontAttributes = FontAttributes.Bold,
		TextColor = Colors.Black,
		LineBreakMode = LineBreakMode.NoWrap,
		HorizontalTextAlignment = alinhamento,
		VerticalTextAlignment = TextAlignment.Center,
	};

	private static Entry CriarCampo(string chave, string campo)
	{
		var entrada = new Entry
		{
			Placeholder = T(chave),
			FontSize = Px(14),
			TextColor = Colors.Black,
			PlaceholderColor = Color.FromArgb("#B4B4B8"),
			BackgroundColor = Colors.White,
			MinimumHeightRequest = 0,
			IsTextPredictionEnabled = false,
			IsSpellCheckEnabled = false,
		};
		entrada.SetBinding(Entry.TextProperty, new Binding(campo));
		return entrada;
	}

	private static BotaoCombo CriarBotaoData(FiltroPeriodo periodo, bool fim)
	{
		BotaoCombo? botao = null;
		var abrir = new Command(async () => await (fim
			? CalendarioPage.AbrirAsync(botao!, periodo.Fim, periodo.Inicio, periodo.DefinirFim)
			: CalendarioPage.AbrirAsync(botao!, periodo.Inicio, null, periodo.DefinirInicio)));
		botao = new BotaoCombo(T(fim ? "PedidoTela_TituloVC_BtnFim" : "PedidoTela_TituloVC_BtnInicio"), abrir) { BindingContext = periodo };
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
				FontSize = Px(Colunas[i].FonteTitulo),
				FontAttributes = FontAttributes.Bold,
				TextColor = Colors.White,
				BackgroundColor = Color.FromArgb("#808080"),
				LineBreakMode = LineBreakMode.TailTruncation,
				HorizontalTextAlignment = TextAlignment.Center,
				VerticalTextAlignment = TextAlignment.Center,
				Margin = new Thickness(0, 0, Px(Colunas[i].Vao), 0),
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
		lista.SetBinding(ItemsView.ItemsSourceProperty, new Binding(nameof(TitulosViewModel.Titulos)));
		return lista;
	}

	private Grid CriarLinha()
	{
		var linha = CriarGrade(Colunas.Select(c => c.Peso).ToArray());
		linha.HeightRequest = 44;
		linha.SetBinding(BackgroundColorProperty, new Binding(nameof(Titulo.CorLinha)));

		for (var i = 0; i < Colunas.Length; i++)
		{
			var coluna = Colunas[i];
			var texto = new Label
			{
				FontSize = 14,
				TextColor = Colors.Black,
				LineBreakMode = coluna.Quebra ? LineBreakMode.WordWrap : LineBreakMode.TailTruncation,
				HorizontalTextAlignment = coluna.Quebra ? TextAlignment.Start : TextAlignment.Center,
				VerticalTextAlignment = TextAlignment.Center,
				Margin = new Thickness(i == 0 ? 2 : 0, 0, i == 0 ? 1 : coluna.Vao + 1, 0),
			};
			texto.SetBinding(Label.TextProperty, new Binding(coluna.Campo, stringFormat: coluna.Formato));
			if (coluna.CampoCor is not null)
				texto.SetBinding(Label.TextColorProperty, new Binding(coluna.CampoCor));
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

	private static Grid CriarTotais()
	{
		var totais = CriarGrade(8, 155, 2, 158, 8, 140, 3, 189, 24, 119, 3, 207, 8);
		totais.BackgroundColor = CorTotais;
		totais.RowDefinitions = [new(Px(7)), new(Px(21)), new(Px(2)), new(Px(21)), new(GridLength.Star)];

		static Label Texto(double fonte, TextAlignment alinhamento) => new()
		{
			FontSize = Px(fonte),
			FontAttributes = FontAttributes.Bold,
			TextColor = Colors.White,
			LineBreakMode = LineBreakMode.TailTruncation,
			HorizontalTextAlignment = alinhamento,
			VerticalTextAlignment = TextAlignment.Center,
		};

		void Total(string chave, string campo, int coluna, int linha, double fonte = 17)
		{
			var rotulo = Texto(17, TextAlignment.End);
			rotulo.Text = T(chave);
			totais.Add(rotulo, coluna, linha);
			var valor = Texto(fonte, TextAlignment.Start);
			valor.SetBinding(Label.TextProperty, new Binding($"{nameof(TitulosViewModel.Totais)}.{campo}"));
			totais.Add(valor, coluna + 2, linha);
		}

		Total("TitulosFooterAVencer", nameof(TotaisTitulos.AVencerTexto), 1, 1);
		Total("TitulosFooterEmAberto", nameof(TotaisTitulos.EmAbertoTexto), 5, 1);
		Total("TitulosFooterQtdTotal", nameof(TotaisTitulos.Quantidade), 9, 1, 18);
		Total("TitulosFooterVencido", nameof(TotaisTitulos.VencidoTexto), 1, 3);
		Total("TitulosFooterLiquidado", nameof(TotaisTitulos.LiquidadoTexto), 5, 3);
		Total("TitulosFooterValorTotal", nameof(TotaisTitulos.TotalTexto), 9, 3, 18);
		return totais;
	}
}
