using System.Windows.Input;
using PegadaMVM.Behaviors;

namespace PegadaMVM.Controls;

/// <summary>
/// Filtro sem fundo (BotaoComboIOS do PegadaMV): so o titulo ou, com algo escolhido, o titulo menor em cima e o valor embaixo.
/// </summary>
public class BotaoCombo : ContentView
{
	private static readonly Color CinzaEscuro = Color.FromArgb("#555555");

	public static readonly BindableProperty ValorProperty =
		BindableProperty.Create(nameof(Valor), typeof(string), typeof(BotaoCombo), null, propertyChanged: (view, _, _) => ((BotaoCombo)view).Atualizar());

	private readonly Label _tituloUnico;
	private readonly Label _tituloMenor;
	private readonly Label _valor;
	private readonly Grid _comValor;

	/// <param name="fator">Quanto crescem as letras; sem ele, o da tela.</param>
	public BotaoCombo(string titulo, ICommand comando, double? fator = null)
	{
		var escala = fator ?? EscalaTela.Fator;
		_tituloUnico = CriarRotulo(15 * escala, CinzaEscuro, LineBreakMode.MiddleTruncation);
		_tituloMenor = CriarRotulo(12 * escala, CinzaEscuro, LineBreakMode.TailTruncation);
		_valor = CriarRotulo(12 * escala, Colors.Black, LineBreakMode.TailTruncation);
		_tituloUnico.Text = _tituloMenor.Text = titulo;
		_tituloMenor.FontAttributes = FontAttributes.Bold;
		// Sobe sem margem: com menos altura o iOS corta a parte de baixo das letras.
		_valor.TranslationY = -2.5 * escala;
		_comValor = new Grid { RowDefinitions = [new(GridLength.Star), new(GridLength.Star)], Padding = new Thickness(5 * escala, 0), InputTransparent = true };
		_comValor.Add(_tituloMenor);
		_comValor.Add(_valor, 0, 1);
		Content = new Grid { BackgroundColor = Colors.Transparent, Children = { _tituloUnico, _comValor } };
		GestureRecognizers.Add(new TapGestureRecognizer { Command = comando });
		Atualizar();
	}

	public string? Valor
	{
		get => (string?)GetValue(ValorProperty);
		set => SetValue(ValorProperty, value);
	}

	private static Label CriarRotulo(double fonte, Color cor, LineBreakMode corte) => new()
	{
		FontSize = fonte,
		TextColor = cor,
		LineBreakMode = corte,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
		InputTransparent = true,
	};

	private void Atualizar()
	{
		_valor.Text = Valor;
		_comValor.IsVisible = !string.IsNullOrEmpty(Valor);
		_tituloUnico.IsVisible = !_comValor.IsVisible;
	}
}
