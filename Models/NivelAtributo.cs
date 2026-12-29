using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>
/// Um valor selecionavel dentro do popup de um nivel (ex: "FEMININO" dentro de Genero,
/// vindo de TBT_NIVEL_ATRIBUTO). Mesma forma do NivelAtributoResult do app Xamarin de
/// referencia - ver NivelService.GetNivelAsync.
///
/// O item sintetico "TODOS" (sempre o primeiro, so quando o nivel permite selecao
/// multipla) usa CodAtributo = "-1", igual ao app de referencia.
/// </summary>
public partial class NivelAtributo : ObservableObject
{
	public string CodNivel { get; set; } = string.Empty;
	public string CodAtributo { get; set; } = string.Empty;
	public string Descricao { get; set; } = string.Empty;
	public int Ordem { get; set; }

	[ObservableProperty]
	private bool isSelected;

	public bool EhTodos => CodAtributo == "-1";
}
