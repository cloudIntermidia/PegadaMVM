namespace PegadaMVM.Models;

/// <summary>Dados do "Relatorio de Pronta Entrega": o cabecalho com os filtros e as linhas da lista.</summary>
public class ImpressaoProntaEntrega
{
	public string Versao { get; init; } = string.Empty;
	public byte[]? Logo { get; init; }

	/// <summary>A consulta que trouxe a lista; nula antes da primeira.</summary>
	public ConsultaProntaEntrega? Consulta { get; init; }

	public string Segmento { get; init; } = string.Empty;
	public string Fabrica { get; init; } = string.Empty;
	public string Linha { get; init; } = string.Empty;

	public bool ExibirPreco { get; init; }

	/// <summary>Cliente de outro pais: tamanhos BR em cima e os do pais dele (EX) embaixo.</summary>
	public bool Estrangeiro { get; init; }

	public IReadOnlyList<ModeloProntaEntrega> Itens { get; init; } = [];

	public required Func<ModeloProntaEntrega, IReadOnlyList<GradeImpressa>> Grades { get; init; }

	/// <summary>Foto ja reduzida; nula quando o produto nao tem.</summary>
	public required Func<string, Task<byte[]?>> BuscarFotoAsync { get; init; }
}

/// <summary>Caixas iguais de um item: pares de cada tamanho e quantas caixas ha.</summary>
public record GradeImpressa(int QtdCaixas, IReadOnlyList<TamanhoImpresso> Tamanhos)
{
	public int ParesCaixa { get; } = Tamanhos.Sum(t => t.Pares);

	public int TotalPares => ParesCaixa * QtdCaixas;
}

/// <param name="DescricaoPais">O mesmo tamanho no pais do cliente.</param>
public record TamanhoImpresso(string Descricao, string DescricaoPais, int Pares);
