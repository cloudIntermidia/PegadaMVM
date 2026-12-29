using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;
using PegadaMVM.Idiomas;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views.Shared;

/// <summary>Barra inferior: icone em cima e descricao embaixo; a aba aberta fica azul (NavegacaoBottomView do PegadaMV).</summary>
public partial class BottomTabBarView : ContentView
{
	private static readonly Color CorSelecionada = Color.FromArgb("#253E80");

	private static readonly (string Aba, string Texto, string Icone)[] Itens =
	[
		(Abas.Catalogo, "NavegacaoCatalogo", "tab_catalogo"),
		(Abas.ProntaEntrega, "NavegacaoProntaEntrega", "tab_pexpresso"),
		(Abas.Carrinho, "NavegacaoCarrinho", "tab_carrinho"),
		(Abas.Negocio, "NavegacaoNegocio", "tab_negocio"),
		(Abas.PedidoFacil, "NavegacaoPedidoFacil", "tab_pedidofacil"),
		(Abas.Mais, "NavegacaoMais", "tab_mais"),
	];

	private readonly List<(string Aba, string Icone, Button Botao)> _botoes = [];
	private MainTabsViewModel? _viewModel;

	public BottomTabBarView()
	{
		InitializeComponent();
	}

	protected override void OnBindingContextChanged()
	{
		base.OnBindingContextChanged();
		if (_viewModel == BindingContext)
			return;

		if (_viewModel is not null)
			_viewModel.PropertyChanged -= AoMudarViewModel;

		_viewModel = BindingContext as MainTabsViewModel;
		if (_viewModel is null)
			return;

		_viewModel.PropertyChanged += AoMudarViewModel;
		CriarAbas(_viewModel);
		MarcarSelecionada();
	}

	private void AoMudarViewModel(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(MainTabsViewModel.TabSelecionada))
			MarcarSelecionada();
	}

	private void CriarAbas(MainTabsViewModel viewModel)
	{
		AreaAbas.Clear();
		AreaAbas.ColumnDefinitions.Clear();
		_botoes.Clear();

		foreach (var (aba, texto, icone) in Itens.Where(i => viewModel.PodeAbrir(i.Aba)))
		{
			var botao = new Button
			{
				Style = (Style)Application.Current!.Resources["BotaoTab"],
				Text = Traducao.Instancia[texto],
				Command = viewModel.SelecionarTabCommand,
				CommandParameter = aba,
			};

			var coluna = _botoes.Count;
			AreaAbas.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
			AreaAbas.Add(botao, coluna);
			if (aba == Abas.Carrinho)
				AreaAbas.Add(CriarBadge(), coluna);

			_botoes.Add((aba, icone, botao));
		}
	}

	/// <summary>Carrinhos abertos do atendimento, no canto do icone.</summary>
	private static Border CriarBadge()
	{
		var quantidade = new Label { TextColor = Colors.White, FontSize = 10, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		quantidade.SetBinding(Label.TextProperty, new Binding(nameof(MainTabsViewModel.QtdCarrinhos)));

		var badge = new Border
		{
			BackgroundColor = Colors.Red,
			Stroke = Colors.Transparent,
			StrokeShape = new RoundRectangle { CornerRadius = 10 },
			WidthRequest = 20,
			HeightRequest = 20,
			TranslationX = 24,
			TranslationY = -12,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			InputTransparent = true,
			Content = quantidade,
		};
		badge.SetBinding(IsVisibleProperty, new Binding(nameof(MainTabsViewModel.TemCarrinhos)));
		return badge;
	}

	/// <summary>Nas telas abertas pelo menu Mais nenhuma aba fica marcada, como no PegadaMV.</summary>
	private void MarcarSelecionada()
	{
		foreach (var (aba, icone, botao) in _botoes)
		{
			var selecionada = aba == _viewModel?.TabSelecionada;
			botao.TextColor = selecionada ? CorSelecionada : Colors.Black;
			botao.ImageSource = selecionada ? $"{icone}_sel.png" : $"{icone}.png";
		}
	}
}
