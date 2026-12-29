using System.Globalization;

namespace PegadaMVM.Converters;

/// <summary>Inverte um bool. Usado para desabilitar o botao "Entrar" enquanto IsBusy for true.</summary>
public class InvertedBoolConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> value is bool b && !b;

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> value is bool b && !b;
}
