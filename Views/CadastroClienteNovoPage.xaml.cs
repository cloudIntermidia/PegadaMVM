using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class CadastroClienteNovoPage : ContentPage
{
	private const double Largura = 1024;
	private const double AlturaBarra = 44;
	private const double AlturaFormulario = 660;

	private double _fator;

	public CadastroClienteNovoViewModel ViewModel { get; }

	public CadastroClienteNovoPage(CadastroClienteNovoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = ViewModel = viewModel;

		var textos = Traducao.Instancia;
		abas.DefinirAbas(textos["PegCadClienteSegEnderecoPrincipal"], textos["PegCadClienteSegEnderecoCobranca"],
			textos["PegCadClienteSegEnderecoEntrega"], textos["PegCadClienteSegDadosBancarios"]);
		abas.AbaSelecionada += aba =>
		{
			painelPrincipal.IsVisible = aba == 0;
			painelCobranca.IsVisible = aba == 1;
			painelEntrega.IsVisible = aba == 2;
			painelBanco.IsVisible = aba == 3;
		};

		viewModel.CarregarCommand.Execute(null);
	}

	private void AoMudarTamanho(object? sender, EventArgs e)
	{
		if (raiz.Width <= 0 || raiz.Height <= 0)
			return;

		var fator = Math.Max(1, Math.Min(raiz.Width / Largura, raiz.Height / (AlturaBarra + AlturaFormulario)));
		if (Math.Abs(fator - _fator) < 0.001)
			return;

		_fator = fator;
		barra.WidthRequest = formulario.WidthRequest = Largura * fator;
		barra.HeightRequest = AlturaBarra * fator;
		formulario.HeightRequest = AlturaFormulario * fator;
		EscalaQuadro.Aplicar(barra, fator);
		EscalaQuadro.Aplicar(formulario, fator);
	}

	protected override bool OnBackButtonPressed()
	{
		ViewModel.FecharCommand.Execute(null);
		return true;
	}
}
