using PegadaMVM.Idiomas;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Controls;

/// <summary>Teclado 7-8-9 / 4-5-6 / 1-2-3 / Limpar-0-Fechar das grades.</summary>
public class TecladoNumerico : Grid
{
	public static readonly BindableProperty EditorProperty =
		BindableProperty.Create(nameof(Editor), typeof(EditorGrade), typeof(TecladoNumerico), propertyChanged: (t, _, _) => ((TecladoNumerico)t).Montar());

	public EditorGrade? Editor
	{
		get => (EditorGrade?)GetValue(EditorProperty);
		set => SetValue(EditorProperty, value);
	}

	public Color CorTecla { get; set; } = Color.FromArgb("#B3F2F2F2");

	public double FonteTecla { get; set; } = 26;

	public double FonteTexto { get; set; } = 17;

	public FontAttributes AtributosTecla { get; set; } = FontAttributes.Bold;

	public Color CorTexto { get; set; } = Colors.Black;

	public Color CorBorda { get; set; } = Colors.Transparent;

	public int RaioTecla { get; set; }

	/// <summary>As propriedades do XAML ja foram lidas quando o Editor chega pelo binding.</summary>
	private void Montar()
	{
		Children.Clear();
		if (Editor is not { } editor)
			return;

		RowDefinitions = [new(), new(), new(), new()];
		ColumnDefinitions = [new(), new(), new()];

		string[] digitos = ["7", "8", "9", "4", "5", "6", "1", "2", "3"];
		for (var i = 0; i < digitos.Length; i++)
			Adicionar(digitos[i], i / 3, i % 3, FonteTecla, editor.DigitarCommand, digitos[i]);

		Adicionar(Traducao.Instancia["PedidoTela_Global_Limpar"], 3, 0, FonteTexto, editor.LimparCommand, null);
		Adicionar("0", 3, 1, FonteTecla, editor.DigitarCommand, "0");
		Adicionar(Traducao.Instancia["ProntaEntregaTecladoFechar"], 3, 2, FonteTexto, editor.AlternarTecladoCommand, null);
	}

	private void Adicionar(string texto, int linha, int coluna, double fonte, System.Windows.Input.ICommand comando, string? parametro) =>
		this.Add(new Button
		{
			Text = texto,
			FontSize = fonte,
			FontAttributes = AtributosTecla,
			TextColor = CorTexto,
			BackgroundColor = CorTecla,
			CornerRadius = RaioTecla,
			BorderColor = CorBorda,
			BorderWidth = CorBorda == Colors.Transparent ? 0 : 1,
			Padding = 0,
			Command = comando,
			CommandParameter = parametro,
		}, coluna, linha);
}
