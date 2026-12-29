namespace PegadaMVM.Models;

/// <summary>Tudo o que o Relatorio de Pedidos imprime.</summary>
public class ImpressaoPedido
{
	public string Versao { get; init; } = string.Empty;
	public byte[]? Logo { get; init; }
	public IReadOnlyList<PedidoImpresso> Pedidos { get; init; } = [];
	public Func<string, Task<byte[]?>> BuscarFotoAsync { get; init; } = _ => Task.FromResult<byte[]?>(null);
}

public record PedidoImpresso(Carrinho Carrinho, EnderecoCliente? Endereco, IReadOnlyList<ItemCarrinho> Itens, IReadOnlyDictionary<int, List<GradeTamanho>> Grades);

/// <summary>Endereco principal do cliente.</summary>
public class EnderecoCliente
{
	public string? Endereco { get; set; }
	public string? Bairro { get; set; }
	public string? Cidade { get; set; }
	public string? UF { get; set; }
	public string? Telefone { get; set; }
}
