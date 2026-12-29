using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class CopiaPedidoPage : ContentPage
{
	private readonly CopiaPedidoViewModel _viewModel;

	public CopiaPedidoPage(CopiaPedidoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		viewModel.CarregarCommand.Execute(null);
	}

	private void AoTocarCliente(object? sender, TappedEventArgs e) =>
		_viewModel.SelecionarCommand.Execute((sender as BindableObject)?.BindingContext as Cliente);
}
