namespace PegadaMVM.Services.Sync.Contracts;

/// <summary>
/// Configuracao de uma tabela a sincronizar, como retornada pelo endpoint GetTablesConfiguration
/// do servidor (mesmo backend/contrato ja usado pelo app Xamarin de referencia). Os nomes e
/// tipos espelham exatamente o que o servidor envia - nao mude sem confirmar com o backend.
/// </summary>
public class SyncTableConfig
{
	public int Id { get; set; }

	/// <summary>Nome real da tabela no servidor (ex: TBT_CLIENTE).</summary>
	public string NomeTabela { get; set; } = string.Empty;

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
}
