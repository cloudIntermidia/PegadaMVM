namespace PegadaMVM.Controls;

/// <summary>Controle que calcula os proprios tamanhos a partir do fator da tela.</summary>
public interface IEscalavel
{
	void Escalar(double fator);
}

/// <summary>
/// Amplia uma cena desenhada com os frames do PegadaIOS (base de 1024 pontos): multiplica posicao, tamanho, fonte e
/// espacamento de cada item. Nao usa Scale, que deixa o texto borrado e desloca a area de toque.
/// </summary>
public static class EscalaQuadro
{
	private record Original(Rect Frame, double Fonte, Thickness Espaco);

	private static readonly BindableProperty OriginalProperty =
		BindableProperty.CreateAttached("Original", typeof(Original), typeof(EscalaQuadro), null);

	public static void Aplicar(AbsoluteLayout quadro, double fator)
	{
		foreach (var filho in quadro.Children.OfType<View>())
		{
			var frame = LerOriginal(filho).Frame;

			// O tamanho do Switch e fixo no iOS: fica no centro do frame ampliado e cresce pelo Scale.
			if (filho is Switch)
			{
				var centro = new Point(frame.Center.X * fator, frame.Center.Y * fator);
				AbsoluteLayout.SetLayoutBounds(filho, new Rect(centro.X - frame.Width / 2, centro.Y - frame.Height / 2, frame.Width, frame.Height));
				filho.Scale = fator;
				continue;
			}

			AbsoluteLayout.SetLayoutBounds(filho, new Rect(frame.X * fator, frame.Y * fator, frame.Width * fator, frame.Height * fator));
			EscalarConteudo(filho, fator);
		}
	}

	private static Original LerOriginal(View view)
	{
		if (view.GetValue(OriginalProperty) is Original original)
			return original;

		original = new Original(
			AbsoluteLayout.GetLayoutBounds(view),
			view switch { Label l => l.FontSize, InputView i => i.FontSize, _ => 0 },
			(view as Border)?.Padding ?? default);
		view.SetValue(OriginalProperty, original);
		return original;
	}

	private static void EscalarConteudo(View view, double fator)
	{
		var original = LerOriginal(view);
		switch (view)
		{
			case IEscalavel escalavel:
				escalavel.Escalar(fator);
				break;
			case Label label:
				label.FontSize = original.Fonte * fator;
				break;
			case InputView campo:
				campo.FontSize = original.Fonte * fator;
				break;
			case Border border:
				border.Padding = new Thickness(original.Espaco.Left * fator, original.Espaco.Top * fator, original.Espaco.Right * fator, original.Espaco.Bottom * fator);
				if (border.Content is { } conteudo)
					EscalarConteudo(conteudo, fator);
				break;
			case AbsoluteLayout interno:
				Aplicar(interno, fator);
				break;
			case Layout layout:
				foreach (var filho in layout.Children.OfType<View>())
					EscalarConteudo(filho, fator);
				break;
		}
	}
}
