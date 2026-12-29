using PegadaMVM.Behaviors;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class CatalogoCombinacoesView : ContentView
{
	/// <summary>CatalogoCombinacoesLinhas/Colunas do PegadaMV: 9 cores inteiras na tela, em qualquer iPad.</summary>
	private const int LinhasVisiveis = 3;
	private const int Colunas = 3;

	public static readonly BindableProperty AlturaCardProperty =
		BindableProperty.Create(nameof(AlturaCard), typeof(double), typeof(CatalogoCombinacoesView), 190d);

	public static readonly BindableProperty FatorCardProperty =
		BindableProperty.Create(nameof(FatorCard), typeof(double), typeof(CatalogoCombinacoesView), 1d);

	private readonly CatalogoCombinacoesViewModel _viewModel;
	private bool _listaLigada;

	public CatalogoCombinacoesView(CatalogoCombinacoesViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;

		AreaLista.SizeChanged += (_, _) => AjustarCard();
		ConfigurarTrocaDeModelo();
	}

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

	private void AjustarCard()
	{
		if (AreaLista.Height <= 0 || AreaLista.Width <= 0)
			return;

		AlturaCard = Math.Floor(AreaLista.Height / LinhasVisiveis);
		FatorCard = EscalaCelula.CalcularFator(AreaLista.Width / Colunas, AlturaCard);

		// Os produtos chegam antes de a tela ter tamanho: a lista so e montada com a medida certa do card.
		if (_listaLigada)
			return;

		_listaLigada = true;
		Lista.ItemsSource = _viewModel.Produtos;
		_viewModel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(CatalogoCombinacoesViewModel.Produtos))
				Lista.ItemsSource = _viewModel.Produtos;
		};
	}

	/// <summary>Windows: setas ao lado da referencia. iPad e Android: deslizar para a esquerda = proximo modelo.</summary>
	private void ConfigurarTrocaDeModelo()
	{
		SetaAnterior.IsVisible = SetaProximo.IsVisible = DeviceInfo.Platform == DevicePlatform.WinUI;

#if IOS
		Lista.HandlerChanged += (_, _) =>
		{
			if (Lista.Handler?.PlatformView is not UIKit.UIView nativa)
				return;

			// A rolagem consome o toque: o gesto vai na propria lista e reconhece junto com ela.
			AdicionarGesto(nativa, UIKit.UISwipeGestureRecognizerDirection.Left, () => _viewModel.ProximoCommand.Execute(null));
			AdicionarGesto(nativa, UIKit.UISwipeGestureRecognizerDirection.Right, () => _viewModel.AnteriorCommand.Execute(null));
		};
#elif ANDROID
		var esquerda = new SwipeGestureRecognizer { Direction = SwipeDirection.Left };
		esquerda.Swiped += (_, _) => _viewModel.ProximoCommand.Execute(null);
		var direita = new SwipeGestureRecognizer { Direction = SwipeDirection.Right };
		direita.Swiped += (_, _) => _viewModel.AnteriorCommand.Execute(null);
		AreaLista.GestureRecognizers.Add(esquerda);
		AreaLista.GestureRecognizers.Add(direita);
#endif
	}

#if IOS
	private static void AdicionarGesto(UIKit.UIView nativa, UIKit.UISwipeGestureRecognizerDirection direcao, Action acao) =>
		nativa.AddGestureRecognizer(new UIKit.UISwipeGestureRecognizer(acao)
		{
			Direction = direcao,
			ShouldRecognizeSimultaneously = (_, _) => true,
		});
#endif
}
