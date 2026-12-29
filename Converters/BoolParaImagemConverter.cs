using System.Globalization;

namespace PegadaMVM.Converters;

/// <summary>
/// bool vira nome de imagem - ConverterParameter="arquivo_false.png,arquivo_true.png".
/// Equivalente ao BoleanoParaImagem do app Xamarin de referencia.
/// </summary>
public class BoolParaImagemConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		var opcoes = (parameter as string)?.Split(',');
		if (opcoes is not { Length: 2 })
			return null;

		var marcado = value is bool b && b;
		var arquivo = marcado ? opcoes[1] : opcoes[0];
		return string.IsNullOrWhiteSpace(arquivo) ? null : arquivo;
	}

	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
