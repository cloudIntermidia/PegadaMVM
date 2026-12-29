using System.ComponentModel;
using PegadaMVM.Behaviors;
using PegadaMVM.Controls;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class ProntaEntregaView : ContentView
{
	private const int LinhasVisiveis = 6;
	private const double AlturaBarra = 92;
	private const double AlturaFaixa = 30;
	private const double AlturaMinimaDetalhe = 300;
	private const double LarguraFoto = 260;

	/// <summary>O que a grade precisa ao lado da foto.</summary>
	private const double LarguraMinimaGrade = 860;

	public static readonly BindableProperty AlturaLinhaProperty =
		BindableProperty.Create(nameof(AlturaLinha), typeof(double), typeof(ProntaEntregaView), 36d);

	private readonly ProntaEntregaViewModel _viewModel;
	private readonly Button[] _botoesBarra;

	public ProntaEntregaView(ProntaEntregaViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		_botoesBarra = [BotaoNivel1, BotaoNivel2, BotaoNivel3];
		AreaTabela.Content = new TabelaProntaEntrega(viewModel);

		foreach (var botao in _botoesBarra.Append(BotaoFiltros))
			botao.FontSize = 16 * EscalaTela.Fator;

		Loaded += (_, _) => _viewModel.AparecerCommand.Execute(null);
		Unloaded += (_, _) => _viewModel.Desaparecer();
		SizeChanged += (_, _) => AjustarAlturas();
		_viewModel.PropertyChanged += AoMudarEstado;
		_viewModel.Niveis.PropertyChanged += AoMudarNiveis;
	}

	/// <summary>Um sexto da altura da lista.</summary>
	public double AlturaLinha
	{
		get => (double)GetValue(AlturaLinhaProperty);
		set => SetValue(AlturaLinhaProperty, value);
	}

	public Task ConsultarProdutoAsync(PedidoProntaEntrega pedido) => _viewModel.ConsultarProdutoAsync(pedido);

	private void AoMudarEstado(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(ProntaEntregaViewModel.IsMaisFiltrosAberto) when !_viewModel.IsMaisFiltrosAberto:
				CampoPesquisa.Unfocus();
				break;
			case nameof(ProntaEntregaViewModel.CalendarioAberto) when _viewModel.CalendarioAberto:
				CampoPesquisa.Unfocus();
				Calendario.Abrir();
				break;
			case nameof(ProntaEntregaViewModel.PopupTabelaAberto) when _viewModel.PopupTabelaAberto:
				PosicionarPopupTabela();
				break;
			case nameof(ProntaEntregaViewModel.TabelaPrecoSelecionada):
				AjustarFonteTabela();
				break;
			case nameof(ProntaEntregaViewModel.Modelos) when _viewModel.Modelos.Count > 0:
				// Resultado novo comeca do inicio, mesmo que a lista anterior estivesse rolada.
				Dispatcher.Dispatch(() => Lista.ScrollTo(0, position: ScrollToPosition.Start, animate: false));
				break;
		}
	}

	private void AoMudarNiveis(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName != nameof(FiltroNiveis.PopupAberto))
			return;

		if (_viewModel.Niveis.PopupAberto)
			PosicionarPopupNivel();
		else
			CampoPesquisaNivel.Unfocus();
	}

	/// <summary>Sempre 6 linhas inteiras na lista; elas so diminuem se o detalhe ficar sem espaco.</summary>
	private void AjustarAlturas()
	{
		if (Width <= 0 || Height <= 0)
			return;

		var faixa = AlturaFaixa * EscalaTela.Fator;
		var disponivel = Height - AlturaBarra - 2 * faixa;
		var linha = Math.Min(Math.Floor(36 * EscalaTela.Fator), Math.Floor((disponivel - AlturaMinimaDetalhe) / LinhasVisiveis));
		linha = Math.Max(linha, 24);

		Raiz.RowDefinitions[1].Height = Raiz.RowDefinitions[3].Height = faixa;
		Raiz.RowDefinitions[2].Height = linha * LinhasVisiveis;
		AlturaLinha = linha;

		var alturaDetalhe = disponivel - linha * LinhasVisiveis;
		var foto = EscalaTela.Fator > 1 ? Math.Min(Math.Floor(alturaDetalhe * 1.15), Width - LarguraMinimaGrade) : LarguraFoto;
		Detalhe.ColumnDefinitions[0].Width = Math.Max(LarguraFoto, foto);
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

		var opcoes = _viewModel.Niveis.OpcoesVisiveis;
		var largura = Math.Clamp(MedirLargura(opcoes.Select(o => o.Descricao), 16) + recuosLinha, 220, Width - 16);
		var indice = _viewModel.Niveis.IndiceAberto;
		var topo = 10d;
		double x;

		if (indice < _botoesBarra.Length)
		{
			topo = Barra.RowDefinitions[0].Height.Value;
			x = _botoesBarra[indice].X;
			x = Math.Max(8, Math.Min(x, Width - largura - 8));
		}
		else
		{
			x = (Width - largura) / 2;
		}

		var linhas = Math.Clamp(opcoes.Count, 4, 13);
		var alturaLista = Math.Min(linhas * alturaLinha, Height - topo - alturaFixa - 10);

		if (indice >= _botoesBarra.Length)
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
		var topo = BotaoTabela.Y + BotaoTabela.Height + 12;
		var largura = Math.Max(BotaoTabela.Width, MedirLargura(_viewModel.TabelasPreco.Select(t => t.Descricao), 17) + 42);

		PopupTabela.WidthRequest = Math.Min(largura, Width - x - 16);
		PopupTabela.MaximumHeightRequest = Height - topo - 20;
		PopupTabela.Margin = new Thickness(x, topo, 0, 0);
		SetaTabela.Margin = new Thickness(x + BotaoTabela.Width / 2 - 11, topo - 9, 0, 0);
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
		_viewModel.Niveis.SelecionarCommand.Execute(opcao);
	}
}
