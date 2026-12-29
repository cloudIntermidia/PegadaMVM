using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class SincronizacaoPage : ContentPage
{
	private const double LarguraBase = 1024;
	private const double EscalaMaxima = 1.34;

	private readonly SincronizacaoViewModel _viewModel;

	public SincronizacaoPage(SincronizacaoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _viewModel.ExibirMenuAoAbrirAsync();
	}

	/// <summary>iPad 11"/13": o menu cresce proporcional ao 9,7" (EscalaTela.Fator, PegadaMV).</summary>
	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);

		if (width > 0 && DeviceInfo.Current.Platform != DevicePlatform.WinUI)
			menu.Scale = Math.Clamp(width / LarguraBase, 1, EscalaMaxima);
	}

	/// <summary>Como o alerta do iOS, o menu so sai escolhendo uma opcao; durante a sincronizacao, so pelo Cancelar.</summary>
	protected override bool OnBackButtonPressed() => true;
}
