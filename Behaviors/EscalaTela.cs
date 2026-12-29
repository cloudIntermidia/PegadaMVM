namespace PegadaMVM.Behaviors;

/// <summary>
/// Telas desenhadas com os frames do iPad de 9,7" (1024 de largura). O app so roda deitado e em tela cheia, entao o
/// fator nao muda depois de calculado. No Windows a janela larga nao e uma tela maior: fica 1.
/// </summary>
public static class EscalaTela
{
	private const double LarguraBase = 1024;
	private const double Maximo = 1.34;

	private static double _fator;

	public static double Fator => _fator > 0 ? _fator : _fator = Calcular();

	/// <summary>Medida entre a do iPad de 9,7" e a do de 13".</summary>
	public static double Entre(double menor, double maior) =>
		Math.Round(menor + (maior - menor) * Math.Clamp((Fator - 1) / 0.33, 0, 1), 1);

	private static double Calcular()
	{
		if (DeviceInfo.Platform == DevicePlatform.WinUI)
			return 1;

		var tela = DeviceDisplay.Current.MainDisplayInfo;
		var largura = Math.Max(tela.Width, tela.Height) / tela.Density;
		return Math.Round(Math.Clamp(largura / LarguraBase, 1, Maximo), 2);
	}
}
