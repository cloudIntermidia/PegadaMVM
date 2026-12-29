using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class FechamentoPage : ContentPage
{
	public FechamentoPage(FechamentoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
		viewModel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(FechamentoViewModel.CalendarioAberto) && viewModel.CalendarioAberto)
				Calendario.Abrir();
		};
		viewModel.CarregarCommand.Execute(null);
	}
}
