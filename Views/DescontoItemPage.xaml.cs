using PegadaMVM.Services;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class DescontoItemPage : ContentPage
{
	public DescontoItemPage(DescontosItem descontos)
	{
		InitializeComponent();
		Faixa.Descontos = descontos;
	}

	private async void AoVoltar(object? sender, EventArgs e) => await Dialogo.FecharModalAsync();
}
