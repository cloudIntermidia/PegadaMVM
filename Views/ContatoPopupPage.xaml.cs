using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

/// <summary>Contato aberto de Negocio > Clientes (CadastroContatoPopupView do PegadaMV): quadro de 600 x 400 no meio da tela.</summary>
public partial class ContatoPopupPage : ContentPage
{
	public CadastroContatoViewModel ViewModel { get; }

	public ContatoPopupPage(CadastroContatoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = ViewModel = viewModel;
	}

	protected override bool OnBackButtonPressed()
	{
		ViewModel.FecharCommand.Execute(null);
		return true;
	}
}
