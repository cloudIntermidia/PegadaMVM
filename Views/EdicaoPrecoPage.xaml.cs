using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class EdicaoPrecoPage : ContentPage
{
	public EdicaoPrecoPage(EdicaoPrecoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
		Faixa.Descontos = viewModel.Descontos;
	}
}
