namespace PegadaMVM.Behaviors;

/// <summary>
/// Celula desenhada em posicoes fixas (frames do PegadaIOS, iPad de 9,7"). Aumenta margem, tamanho e
/// fonte dos filhos pelo Fator, que a tela calcula. Porte do EscalaCelula do PegadaMV, mas aplicado
/// antes da primeira medida: no SizeChanged (dentro do passo de layout) o iOS ignora o novo layout
/// das celulas criadas depois, e o texto sai cortado. Uso: Fator no Grid da celula.
/// </summary>
public static class EscalaCelula
{
	public static readonly BindableProperty FatorProperty =
		BindableProperty.CreateAttached("Fator", typeof(double), typeof(EscalaCelula), 0d, propertyChanged: AoMudarFator);

	/// <summary>Margem de baixo fixa: elementos presos ao rodape, acima da descricao.</summary>
	public static readonly BindableProperty MantemBaixoProperty =
		BindableProperty.CreateAttached("MantemBaixo", typeof(bool), typeof(EscalaCelula), false);

	public static readonly BindableProperty EscalaFonteProperty =
		BindableProperty.CreateAttached("EscalaFonte", typeof(bool), typeof(EscalaCelula), false);

	private static readonly BindableProperty OriginalProperty =
		BindableProperty.CreateAttached("Original", typeof(Medidas), typeof(EscalaCelula), null);

	public static double GetFator(BindableObject view) => (double)view.GetValue(FatorProperty);
	public static void SetFator(BindableObject view, double value) => view.SetValue(FatorProperty, value);
	public static bool GetMantemBaixo(BindableObject view) => (bool)view.GetValue(MantemBaixoProperty);
	public static void SetMantemBaixo(BindableObject view, bool value) => view.SetValue(MantemBaixoProperty, value);
	public static bool GetEscalaFonte(BindableObject view) => (bool)view.GetValue(EscalaFonteProperty);
	public static void SetEscalaFonte(BindableObject view, bool value) => view.SetValue(EscalaFonteProperty, value);

	/// <summary>
	/// Quanto a celula ficou maior que a do PegadaIOS (255x184), que nunca diminui. O 2 e a borda de 1 ponto
	/// de cada lado.
	/// </summary>
	public static double CalcularFator(double larguraCelula, double alturaCelula) =>
		Math.Round(Math.Max(1, Math.Min((larguraCelula - 2) / 255, (alturaCelula - 2) / 184)), 2);

	/// <summary>Medidas do XAML: a celula e reaproveitada, entao o fator e sempre sobre o original.</summary>
	private sealed record Medidas(Thickness Margem, double Largura, double Altura, double Fonte);

	private static void AoMudarFator(BindableObject bindable, object antigo, object novo)
	{
		if (bindable is not Layout layout)
			return;

		// O fator chega antes de os filhos existirem; o HandlerChanged vem com a celula montada e ainda sem medida.
		layout.HandlerChanged -= AoCriarCelula;
		layout.HandlerChanged += AoCriarCelula;
		AplicarFilhos(layout);
	}

	private static void AoCriarCelula(object? sender, EventArgs e)
	{
		if (sender is Layout { Handler: not null } layout)
			AplicarFilhos(layout);
	}

	private static void AplicarFilhos(Layout layout)
	{
		// Sem handler os filhos ainda podem estar sem as medidas do XAML.
		if (layout.Handler is null || GetFator(layout) is not (> 0 and var fator))
			return;

		foreach (var filho in layout.Children.OfType<View>())
			Aplicar(filho, fator);
	}

	private static void Aplicar(View view, double fator)
	{
		if (view.GetValue(OriginalProperty) is not Medidas original)
		{
			original = new Medidas(view.Margin, view.WidthRequest, view.HeightRequest, (view as Label)?.FontSize ?? 0);
			view.SetValue(OriginalProperty, original);
		}

		var margem = original.Margem;
		view.Margin = new Thickness(
			margem.Left * fator,
			margem.Top * fator,
			margem.Right * fator,
			GetMantemBaixo(view) ? margem.Bottom : margem.Bottom * fator);

		if (original.Largura > 0)
			view.WidthRequest = original.Largura * fator;
		if (original.Altura > 0)
			view.HeightRequest = original.Altura * fator;
		if (view is Label label && GetEscalaFonte(label))
			label.FontSize = Math.Round(original.Fonte * fator, 1);
	}
}
