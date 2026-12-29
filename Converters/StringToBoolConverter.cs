using System.Globalization;

namespace PegadaMVM.Converters;

/// <summary>Retorna true quando a string nao esta vazia. Usado para mostrar/esconder mensagens de erro.</summary>
public class StringToBoolConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> !string.IsNullOrWhiteSpace(value as string);

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> throw new NotSupportedException();
}
