using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

/// <summary>"Selecao de Cliente" (SelecaoClienteView do PegadaMV).</summary>
public partial class SelecaoClientePage : ContentPage
{
	private readonly SelecaoClienteViewModel _viewModel;

	public SelecaoClientePage(SelecaoClienteViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		viewModel.CarregarCommand.Execute(null);
	}

	private void AoTocarCliente(object? sender, TappedEventArgs e)
	{
		if ((sender as BindableObject)?.BindingContext is Cliente cliente)
			_viewModel.SelecionarCommand.Execute(cliente);
	}

	private void AoTocarInfo(object? sender, TappedEventArgs e)
	{
		if ((sender as BindableObject)?.BindingContext is Cliente cliente)
			_viewModel.AbrirInfoCommand.Execute(cliente);
	}

	private async void AoTocarInicio(object? sender, TappedEventArgs e) =>
		await CalendarioPage.AbrirAsync(CampoInicio, _viewModel.CadastroInicial, null, data => _viewModel.CadastroInicial = data);

	private async void AoTocarFim(object? sender, TappedEventArgs e) =>
		await CalendarioPage.AbrirAsync(CampoFim, _viewModel.CadastroFinal, null, data => _viewModel.CadastroFinal = data);
}
