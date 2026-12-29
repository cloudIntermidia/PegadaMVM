namespace PegadaMVM.Models;

/// <summary>
/// Um item generico de "codigo + descricao" usado nos popups de selecao unica da tela Novo
/// Atendimento (UF, Cidade, Situacao, Classe de Risco, Status, Preposto) - equivalente ao
/// GenericComboResult do app Xamarin de referencia. "-1"/"Todos" e a opcao de limpar o filtro,
/// mesma convencao usada em toda consulta de combo da referencia (PRO_SITUACAO_CLIENTE_COMBO,
/// PRO_CLASSE_RISCO_COMBO_GET, etc).
/// </summary>
public class OpcaoFiltro
{
	public string Codigo { get; set; } = string.Empty;

	public string Descricao { get; set; } = string.Empty;

	public bool EhTodos => Codigo == "-1";
}
