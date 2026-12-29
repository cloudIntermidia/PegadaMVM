using System.Globalization;

namespace PegadaMVM.Converters;

/// <summary>int (ex: Collection.Count) vira bool - maior que zero e true. ConverterParameter="inverter" inverte o resultado.</summary>
public class ContagemParaBoolConverter : IValueConverter
{
	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		var temItens = value is int contagem && contagem > 0;
		return string.Equals(parameter as string, "inverter", StringComparison.OrdinalIgnoreCase) ? !temItens : temItens;
	}

	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
