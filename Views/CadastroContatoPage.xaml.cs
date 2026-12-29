using PegadaMVM.Controls;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class CadastroContatoPage : ContentPage
{
	private const double Largura = 1024;
	private const double Altura = 550;
	private const double AlturaBarra = 44;

	private double _fator = 1;
	private bool _escalado;

	public CadastroContatoViewModel ViewModel { get; }

	public CadastroContatoPage(CadastroContatoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = ViewModel = viewModel;
	}

	public double FonteCelula => 12 * _fator;
	public double AlturaCelula => 20 * _fator;

	private void AoMudarTamanho(object? sender, EventArgs e)
	{
		if (raiz.Width <= 0 || raiz.Height <= 0)
			return;

		var fator = Math.Max(1, Math.Min(raiz.Width / Largura, raiz.Height / Altura));
		if (_escalado && Math.Abs(fator - _fator) < 0.001)
			return;

		_escalado = true;
		_fator = fator;
		fundoBarra.HeightRequest = AlturaBarra * fator;
		formulario.WidthRequest = Largura * fator;
		formulario.HeightRequest = Altura * fator;
		EscalaQuadro.Aplicar(formulario, fator);
		OnPropertyChanged(nameof(FonteCelula));
		OnPropertyChanged(nameof(AlturaCelula));
	}

	/// <summary>O campo so mostra a data depois que o seletor e fechado (-ShowSelectedDate do PegadaIOS).</summary>
	private void AoFecharData(object? sender, FocusEventArgs e) => ViewModel.ConfirmarDataNascimento();

	protected override bool OnBackButtonPressed()
	{
		ViewModel.FecharCommand.Execute(null);
		return true;
	}
}
