using System.ComponentModel;
using PegadaMVM.Behaviors;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class CatalogoView : ContentView
{
	private const int LinhasVisiveis = 3;
	private const int Colunas = 4;
	private const double LarguraBase = 1024;
	private const double FatorMaximo = 1.34;

	public static readonly BindableProperty AlturaCardProperty =
		BindableProperty.Create(nameof(AlturaCard), typeof(double), typeof(CatalogoView), 190d);

	public static readonly BindableProperty FatorCardProperty =
		BindableProperty.Create(nameof(FatorCard), typeof(double), typeof(CatalogoView), 1d);

	private readonly CatalogoViewModel _viewModel;
	private readonly Button[] _botoesBarra;
	private double _fator = 1;

	public CatalogoView(CatalogoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		_botoesBarra = [BotaoNivel1, BotaoNivel2, BotaoNivel3, BotaoNivel4, BotaoNivel5, BotaoNivel6];

		Loaded += (_, _) => _viewModel.AparecerCommand.Execute(null);
		Unloaded += (_, _) => _viewModel.Desaparecer();
		SizeChanged += (_, _) => AjustarEscala();
		AreaGrade.SizeChanged += (_, _) => AjustarAlturaCard();
		_viewModel.PropertyChanged += AoMudarEstado;
	}

	/// <summary>Um terco da area da grade: tres linhas inteiras na tela.</summary>
	public double AlturaCard
	{
		get => (double)GetValue(AlturaCardProperty);
		set => SetValue(AlturaCardProperty, value);
	}

	/// <summary>Quanto o card e maior que a celula do PegadaIOS; nunca diminui.</summary>
	public double FatorCard
	{
		get => (double)GetValue(FatorCardProperty);
		set => SetValue(FatorCardProperty, value);
	}

	private void AoMudarEstado(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(CatalogoViewModel.PopupNivelAberto) when _viewModel.PopupNivelAberto:
				PosicionarPopupNivel();
				break;
			case nameof(CatalogoViewModel.PopupNivelAberto):
				CampoPesquisaNivel.Unfocus();
				break;
			case nameof(CatalogoViewModel.IsMaisFiltrosAberto) when !_viewModel.IsMaisFiltrosAberto:
				CampoPesquisa.Unfocus();
				break;
			case nameof(CatalogoViewModel.PopupTabelaAberto) when _viewModel.PopupTabelaAberto:
				PosicionarPopupTabela();
				break;
			case nameof(CatalogoViewModel.PopupImpressaoAberto) when _viewModel.PopupImpressaoAberto:
				PosicionarPopupImpressao();
				break;
			case nameof(CatalogoViewModel.PopupImpressaoAberto):
			case nameof(CatalogoViewModel.EnviaPlanilha):
				CampoEmailPlanilha.Unfocus();
				break;
			case nameof(CatalogoViewModel.TabelaPrecoSelecionada):
				AjustarFonteTabela();
				break;
			case nameof(CatalogoViewModel.Modelos) when _viewModel.TemModelos:
				// Resultado novo comeca do inicio, mesmo que a lista anterior estivesse rolada.
				Dispatcher.Dispatch(() => Grade.ScrollTo(0, position: ScrollToPosition.Start, animate: false));
				break;
		}
	}

	/// <summary>EscalaTela do PegadaMV: a barra foi desenhada para 1024 de largura e cresce no iPad de 11"/13".</summary>
	private void AjustarEscala()
	{
		if (Width <= 0)
			return;

		var fator = Math.Clamp(Width / LarguraBase, 1, FatorMaximo);
		if (Math.Abs(fator - _fator) < 0.001)
			return;

		_fator = fator;
		Barra.HeightRequest = 50 * fator;
		foreach (var botao in _botoesBarra)
			botao.FontSize = 14 * fator;

		IconeFiltroAtivo.WidthRequest = IconeFiltroAtivo.HeightRequest = 26 * fator;
		IconePesquisar.WidthRequest = IconePesquisar.HeightRequest = 30 * fator;
		BotaoFiltros.WidthRequest = 105 * fator;
		BotaoFiltros.HeightRequest = 36 * fator;
		BotaoFiltros.FontSize = 18 * fator;
	}

	private void AjustarAlturaCard()
	{
		if (AreaGrade.Height <= 0 || AreaGrade.Width <= 0)
			return;

		AlturaCard = Math.Floor(AreaGrade.Height / LinhasVisiveis * 2) / 2;
		FatorCard = EscalaCelula.CalcularFator(AreaGrade.Width / Colunas, AlturaCard);
	}

	private double MedirLargura(IEnumerable<string> textos, double fonte)
	{
		Medidor.FontSize = fonte;
		var maior = 0d;

		// A maior largura esta entre os textos mais longos; medir todos seria lento nos niveis grandes.
		foreach (var texto in textos.OrderByDescending(t => t.Length).Take(8))
		{
			Medidor.Text = texto;
			maior = Math.Max(maior, Medidor.Measure(double.PositiveInfinity, double.PositiveInfinity).Width);
		}

		Medidor.Text = null;
		return Math.Ceiling(maior);
	}

	private void PosicionarPopupNivel()
	{
		const double alturaLinha = 42;
		const double alturaFixa = 10 * 2 + 40 + 44 + 8 * 2;
		const double recuosLinha = 10 * 2 + 2 * 2 + 12 * 2 + 20 + 12 + 6;

		var opcoes = _viewModel.OpcoesNivelVisiveis;
		var largura = Math.Clamp(MedirLargura(opcoes.Select(o => o.Descricao), 16) + recuosLinha, 220, Width - 16);
		var indice = _viewModel.IndiceNivelAberto;
		var topo = 10d;
		double x;

		if (indice < CatalogoViewModel.NiveisNaBarra)
		{
			topo = Barra.Height;
			x = Barra.Padding.Left + BarraNiveis.X + _botoesBarra[indice].X;
			x = Math.Max(8, Math.Min(x, Width - largura - 8));
		}
		else
		{
			x = (Width - largura) / 2;
		}

		var linhas = Math.Clamp(opcoes.Count, 4, 13);
		var alturaLista = Math.Min(linhas * alturaLinha, Height - topo - alturaFixa - 10);

		if (indice >= CatalogoViewModel.NiveisNaBarra)
			topo = Math.Max(10, (Height - alturaLista - alturaFixa) * 0.3);

		PopupNivel.WidthRequest = largura;
		PopupNivel.Margin = new Thickness(x, topo, 0, 0);
		ListaNivel.HeightRequest = alturaLista;
		if (opcoes.Count > 0)
			Dispatcher.Dispatch(() => ListaNivel.ScrollTo(0, position: ScrollToPosition.Start, animate: false));
	}

	private void PosicionarPopupTabela()
	{
		var x = BotaoTabela.X;
		var topo = Tira.Y + BotaoTabela.Y + BotaoTabela.Height + 12;
		var largura = Math.Max(BotaoTabela.Width, MedirLargura(_viewModel.TabelasPreco.Select(t => t.Descricao), 17) + 42);

		PopupTabela.WidthRequest = Math.Min(largura, Width - x - 16);
		PopupTabela.MaximumHeightRequest = Height - topo - 20;
		PopupTabela.Margin = new Thickness(x, topo, 0, 0);
		SetaTabela.Margin = new Thickness(x + BotaoTabela.Width / 2 - 11, topo - 9, 0, 0);
	}

	private void PosicionarPopupImpressao()
	{
		const double margem = 10;
		var largura = PopupImpressao.WidthRequest;
		var centroIcone = IconesTira.X + IconeImprimir.X + IconeImprimir.Width / 2;
		var topo = Tira.Y + IconesTira.Y + IconeImprimir.Y + IconeImprimir.Height + 12;
		var x = Math.Max(margem, Math.Min(centroIcone - largura / 2, Width - largura - margem));

		PopupImpressao.Margin = new Thickness(x, topo, 0, 0);
		SetaImpressao.Margin = new Thickness(Math.Clamp(centroIcone - 11, x + 12, x + largura - 34), topo - 9, 0, 0);
	}

	/// <summary>BotaoTabelaPrecoView do PegadaMV: uma linha diminuindo de 15 a 12; se nao couber, duas de 11,5 a 9.</summary>
	private void AjustarFonteTabela()
	{
		var texto = _viewModel.TabelaPrecoSelecionada ?? string.Empty;
		var larguraUtil = BotaoTabela.WidthRequest - BotaoTabela.Padding.HorizontalThickness - 4;

		DescricaoTabela.MaxLines = 1;
		DescricaoTabela.LineBreakMode = LineBreakMode.NoWrap;
		for (var fonte = 15d; fonte >= 12; fonte -= 0.5)
		{
			DescricaoTabela.FontSize = fonte;
			if (MedirLargura([texto], fonte) <= larguraUtil)
				return;
		}

		DescricaoTabela.MaxLines = 2;
		DescricaoTabela.LineBreakMode = LineBreakMode.TailTruncation;
		// 0,95: a quebra por palavra nao aproveita a linha inteira.
		var fonteDuasLinhas = 11.5;
		while (fonteDuasLinhas > 9 && MedirLargura([texto], fonteDuasLinhas) > larguraUtil * 2 * 0.95)
			fonteDuasLinhas -= 0.5;
		DescricaoTabela.FontSize = fonteDuasLinhas;
	}

	private void ListaNivel_SelectionChanged(object? sender, SelectionChangedEventArgs e)
	{
		if (e.CurrentSelection.FirstOrDefault() is not NivelAtributo opcao)
			return;

		// Solta a selecao para o mesmo item poder ser tocado de novo.
		ListaNivel.SelectedItem = null;
		_viewModel.SelecionarOpcaoNivelCommand.Execute(opcao);
	}
}
