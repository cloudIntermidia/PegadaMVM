namespace PegadaMVM.Models;

/// <summary>Uma cor do catalogo com as colunas que so vao na planilha.</summary>
public class ProdutoPlanilha : ModeloCatalogo
{
	public string? DescricaoCor { get; set; }
	public string? QtdCaixa { get; set; }
	public decimal? PrecoOriginal { get; set; }

	/// <summary>Tamanhos da grade separados por "|".</summary>
	public string? Agrupador { get; set; }
}
