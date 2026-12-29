using System.Globalization;

namespace PegadaMVM.Converters;

/// <summary>Formata decimal? como "R$ 63,30" (pt-BR fixo, independente da cultura do aparelho) - null/0 vira string vazia.</summary>
public class PrecoParaTextoConverter : IValueConverter
{
	private static readonly CultureInfo PtBr = new("pt-BR");

	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is decimal preco && preco > 0 ? preco.ToString("C2", PtBr) : string.Empty;

	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
