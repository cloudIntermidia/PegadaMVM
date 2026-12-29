using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class ContatosClientePage : ContentPage
{
	private readonly ContatosClienteViewModel _viewModel;
	private bool _carregou;

	public ContatosClientePage(ContatosClienteViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	/// <summary>Os avisos da carga precisam desta pagina ja na tela.</summary>
	protected override void OnAppearing()
	{
		base.OnAppearing();
		if (_carregou)
			return;

		_carregou = true;
		_viewModel.CarregarCommand.Execute(null);
	}
}
