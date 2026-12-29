namespace PegadaMVM.Models;

/// <summary>O que foi marcado no popup "Impressao do Catalogo" para o PDF.</summary>
public record OpcoesPdfCatalogo(bool QuebraPorModelo, bool ExibirPreco, bool ExibirIcones, bool ExibirEstoque);

/// <summary>Dados do PDF "Catalogo de Produtos".</summary>
public class ImpressaoCatalogo
{
	public string Versao { get; init; } = string.Empty;
	public string Usuario { get; init; } = string.Empty;
	public byte[]? Logo { get; init; }
	public required OpcoesPdfCatalogo Opcoes { get; init; }
	public IReadOnlyList<ProdutoImpresso> Produtos { get; init; } = [];

	/// <summary>Tamanho fixo da foto em pontos (DIMENSOESIMGPDFW/H); nulo = 220 de largura, na proporcao dela.</summary>
	public (double Largura, double Altura)? TamanhoFoto { get; init; }

	/// <summary>Foto ja reduzida; nula quando o produto nao tem.</summary>
	public required Func<string, Task<byte[]?>> BuscarFotoAsync { get; init; }
}

/// <summary>Uma cor do catalogo. Quantidade nula ou zero deixa so o icone.</summary>
public class ProdutoImpresso
{
	public string CodModelo { get; init; } = string.Empty;
	public string? CodProdutoFoto { get; init; }
	public string Descricao { get; init; } = string.Empty;
	public string? DescricaoCompleta { get; init; }
	public string Preco { get; init; } = string.Empty;
	public string PrecoPVL { get; init; } = string.Empty;

	public bool Promocao { get; init; }
	public bool CampeaoVenda { get; init; }
	public bool Midia { get; init; }

	public bool ProntaEntrega { get; init; }

	/// <summary>Caminhao azul no lugar do roxo.</summary>
	public bool SomenteEstoque { get; init; }

	public bool TemEstoqueFuturo { get; init; }
	public bool TemEstoqueAvulso { get; init; }
	public int? Estoque { get; init; }
	public int? EstoqueFuturo { get; init; }
	public int? EstoqueAvulso { get; init; }
}
