using System.ComponentModel;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views.Shared;

public partial class NovoAtendimentoView : ContentView
{
	private const double AlturaOpcao = 42;

	private readonly NovoAtendimentoViewModel _viewModel;

	public NovoAtendimentoView(NovoAtendimentoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		_viewModel.PropertyChanged += AoMudarViewModel;
		Conteudo.SizeChanged += (_, _) => DimensionarListas();
		BotaoTabela.SizeChanged += (_, _) => DimensionarListas();
	}

	private void AoMudarViewModel(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(NovoAtendimentoViewModel.PopupOpcoesAberto) && _viewModel.PopupOpcoesAberto)
			DimensionarOpcoes();
		else if (e.PropertyName == nameof(NovoAtendimentoViewModel.PopupTabelaAberto) && _viewModel.PopupTabelaAberto)
			PosicionarPopupTabela();
	}

	/// <summary>As listas ocupam o que sobra entre a pesquisa e o botao da tabela de preco.</summary>
	private void DimensionarListas()
	{
		var usado = Conteudo.Padding.VerticalThickness + Conteudo.RowSpacing * (Conteudo.RowDefinitions.Count - 1);
		foreach (var filho in Conteudo.Children.OfType<View>().Where(v => v != ListaClientes && v != ListaGrupos))
			usado += filho.Height;

		var altura = Math.Floor(Conteudo.Height - usado);
		if (altura <= 0 || altura == ListaClientes.HeightRequest)
			return;

		ListaClientes.HeightRequest = altura;
		ListaGrupos.HeightRequest = altura;
	}

	/// <summary>Larguras do PegadaMV: 25% da tela, e 75% para as frases da classe de risco. Altura ate metade da tela.</summary>
	private void DimensionarOpcoes()
	{
		ListaOpcoes.WidthRequest = Width * (_viewModel.PopupOpcoesLargo ? 0.75 : 0.25);
		ListaOpcoes.HeightRequest = Math.Min(_viewModel.Opcoes.Count * AlturaOpcao, Height * 0.5);
		if (_viewModel.Opcoes.Count > 0)
			Dispatcher.Dispatch(() => ListaOpcoes.ScrollTo(0, position: ScrollToPosition.Start, animate: false));
	}

	private void PosicionarPopupTabela()
	{
		var topoBotao = BotaoTabela.Y;
		for (var pai = BotaoTabela.Parent as VisualElement; pai is not null && pai != Raiz; pai = pai.Parent as VisualElement)
			topoBotao += pai.Y;

		var baseCard = Raiz.Height - topoBotao + 12;
		PopupTabela.Margin = new Thickness(0, 0, 0, baseCard);
		PopupTabela.MaximumHeightRequest = topoBotao - 40;
		SetaTabela.Margin = new Thickness(0, 0, 0, baseCard - 9);
	}
}
