namespace PegadaMVM.Services.Sync.Contracts;

/// <summary>
/// Metadado de uma coluna, enviado pelo servidor junto de cada bloco de dados (chave
/// "tableinfo" na resposta do GetData). E o que permite montar a tabela SQLite local
/// dinamicamente - este motor de sincronizacao nao precisa de um modelo de banco fixo
/// escrito a mao para cada tabela do cliente.
/// </summary>
public class TableColumnInfo
{
	public string ColumnName { get; set; } = string.Empty;

	/// <summary>
	/// Tipo .NET como string (ex: "System.String", "System.Int32", "System.DateTime"),
	/// exatamente como o servidor envia.
	/// </summary>
	public string DataType { get; set; } = string.Empty;

	public string? ColumnValue { get; set; }
}
