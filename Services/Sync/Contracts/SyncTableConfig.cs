namespace PegadaMVM.Services.Sync.Contracts;

/// <summary>
/// Configuracao de uma tabela a sincronizar, como retornada pelo endpoint GetTablesConfiguration
/// do servidor (mesmo backend/contrato ja usado pelo app Xamarin de referencia). Os nomes e
/// tipos espelham exatamente o que o servidor envia - nao mude sem confirmar com o backend.
/// </summary>
public class SyncTableConfig
{
	public int Id { get; set; }

	private string? _nomeTabelaServidor;

	/// <summary>Nome da tabela real neste aparelho (ex: TBT_CLIENTE), depois do AjustarNomesMV.</summary>
	public string NomeTabela { get; set; } = string.Empty;

	/// <summary>Nome a usar nas chamadas ao servidor (ex: TBT_MV_CLIENTE).</summary>
	public string NomeTabelaServidor => _nomeTabelaServidor ?? NomeTabela;

	/// <summary>Ordem em que as tabelas devem ser sincronizadas.</summary>
	public int Ordem { get; set; }

	/// <summary>1 quando a tabela usa a data de referencia geral; 0 quando usa uma data por usuario.</summary>
	public int IndGenerica { get; set; }

	/// <summary>Tamanho do bloco de paginacao para esta tabela especificamente.</summary>
	public int MaxRegister { get; set; }

	public string TipoSincronizacao { get; set; } = string.Empty;

	public string TipoAcaoTabela { get; set; } = string.Empty;

	/// <summary>Nome da tabela no banco local (pode diferir do nome no servidor).</summary>
	public string NomeTabelaCliente { get; set; } = string.Empty;

	public int IndDelete { get; set; }

	/// <summary>
	/// No Pegada as views do MV se chamam TBT_MV_x, mas neste aparelho a tabela continua TBT_x (mesma
	/// traducao do AjustarNomesBancoTeste, SincronizacaoAction do PegadaMV).
	/// </summary>
	public void AjustarNomesMV()
	{
		var posicao = NomeTabela.IndexOf('_');
		if (posicao > 0 && string.Compare(NomeTabela, posicao, "_MV_", 0, 4, StringComparison.OrdinalIgnoreCase) == 0)
		{
			_nomeTabelaServidor = NomeTabela;
			NomeTabela = NomeTabela.Remove(posicao, 3);
		}

		if (NomeTabelaCliente.StartsWith("MV_", StringComparison.OrdinalIgnoreCase))
			NomeTabelaCliente = NomeTabelaCliente[3..];
	}
}
