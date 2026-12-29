using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class ImpressaoCarrinhoPage : ContentPage
{
	public ImpressaoCarrinhoPage(ImpressaoCarrinhoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
