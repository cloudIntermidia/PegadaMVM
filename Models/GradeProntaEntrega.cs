namespace PegadaMVM.Models;

/// <summary>Um tamanho do cabecalho da grade.</summary>
public record TamanhoPE(string Descricao, string DescricaoPais);

/// <summary>Caixas iguais (mesma distribuicao de tamanhos) livres no estoque.</summary>
public class CaixaPE
{
	public string Agrupador { get; set; } = string.Empty;
	public string? CodGrade { get; set; }
	public int QtdCaixas { get; set; }
	public decimal ParesCaixa { get; set; }

	/// <summary>Pares por tamanho, na ordem do cabecalho; null onde a caixa nao tem o tamanho.</summary>
	public IReadOnlyList<int?> Pares { get; set; } = [];

	/// <summary>Cx. Solic: vai de 0 ate a quantidade de caixas.</summary>
	public GradeTamanho Solicitado { get; set; } = new();
}

/// <summary>
/// Grade da linha selecionada. Por caixa: uma linha por distribuicao de tamanhos. Avulso: um saldo por tamanho,
/// vendido por par.
/// </summary>
public record GradeProntaEntrega(bool EhAvulso, bool Estrangeiro, IReadOnlyList<TamanhoPE> Tamanhos, IReadOnlyList<CaixaPE> Caixas, IReadOnlyList<GradeTamanho> Avulso)
{
	public int SaldoAvulso => Avulso.Sum(t => t.Maximo ?? 0);

	public bool TemPedido => EhAvulso ? Avulso.Any(t => t.Qtd > 0) : Caixas.Any(c => c.Solicitado.Qtd > 0);
}

/// <summary>Um lote (caixa) do estoque de pronta entrega.</summary>
public class LotePE
{
	public string CodItemProntaEntrega { get; set; } = string.Empty;
	public string? CodGrade { get; set; }
	public string? Agrupador { get; set; }
	public string? Localizacao { get; set; }
}
