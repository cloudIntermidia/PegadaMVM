namespace PegadaMVM.Models;

/// <summary>TBT_TIPO_PEDIDO.</summary>
public class TipoPedido
{
	public const string Normal = "5";

	public string CodTipoPedido { get; set; } = string.Empty;

	public string Descricao { get; set; } = string.Empty;

	/// <summary>So oferece semanas dentro do prazo de entrega do preco do produto.</summary>
	public bool ValidaPrazo { get; set; }
}
