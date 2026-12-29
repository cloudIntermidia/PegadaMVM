using System.Globalization;

namespace PegadaMVM.Converters;

/// <summary>
/// Indice (0-based) do botao de nivel tocado vira um deslocamento horizontal em pontos, para
/// o popup de selecao nascer alinhado (aproximadamente) embaixo daquele botao - ver
/// CatalogoView.xaml. E uma aproximacao fixa (largura media de coluna da barra de niveis em
/// iPad), nao uma medicao em tempo real da largura de cada botao.
///
/// Niveis 7/8/9 (indice 6-8) nao tem coluna na barra principal - ficam dentro do painel
/// "+ Filtros", que fica ancorado a direita da tela. Sem o Math.Min abaixo, indice*130
/// jogaria o popup pra fora da tela (ex: indice 8 = 1040pt). Cai na mesma posicao da ultima
/// coluna da barra (indice 5) - aproximado, mas sempre visivel.
/// </summary>
public class IndiceNivelParaTranslacaoXConverter : IValueConverter
{
	private const double LarguraMediaColuna = 130;
	private const int IndiceMaximo = 5;

	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is int indice ? Math.Min(indice, IndiceMaximo) * LarguraMediaColuna : 0d;

	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
