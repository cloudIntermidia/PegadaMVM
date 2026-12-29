namespace PegadaMVM.Views.Shared;

public partial class NovidadesView : ContentView
{
	private const double LarguraCard = 0.6;

	public NovidadesView()
	{
		AplicarEscala(1024);
		InitializeComponent();
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		if (width > 0)
			AplicarEscala(width);
	}

	private void AplicarEscala(double larguraTela)
	{
		var card = larguraTela * LarguraCard;
		Resources["FonteTitulo"] = card * 0.0285;
		Resources["FonteItem"] = card * 0.026;
		Resources["MargemCabecalho"] = new Thickness(card * 0.025, card * 0.022);
		Resources["MargemItem"] = new Thickness(card * 0.025, card * 0.027);
	}
}
