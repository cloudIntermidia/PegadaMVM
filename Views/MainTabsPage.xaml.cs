using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class MainTabsPage : ContentPage
{
	/// <summary>A barra inferior ocupa 8% da tela, como no PegadaMV.</summary>
	private const double ProporcaoBarra = 0.08;
	private const double AlturaMinimaBarra = 60;

	private readonly MainTabsViewModel _viewModel;

	public MainTabsPage(MainTabsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		if (height <= 0)
			return;

		var altura = new GridLength(Math.Round(Math.Max(AlturaMinimaBarra, height * ProporcaoBarra)));
		if (Quadro.RowDefinitions[2].Height != altura)
			Quadro.RowDefinitions[2].Height = altura;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _viewModel.CarregarCommand.ExecuteAsync(null);
	}
}
