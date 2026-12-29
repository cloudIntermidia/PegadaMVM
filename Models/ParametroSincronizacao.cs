using SQLite;

namespace PegadaMVM.Models;

/// <summary>
/// Espelha a tabela real AFV_PARAMETRO_SINCRONIZACAO (ver Resources/Raw/DDL/init.sql e
/// data_init.sql) - URLs de sincronizacao, versao do sistema, credenciais de FTP, etc.
/// </summary>
[Table("AFV_PARAMETRO_SINCRONIZACAO")]
public class ParametroSincronizacao
{
	[PrimaryKey]
	public string CodParametro { get; set; } = string.Empty;

	public string Valor { get; set; } = string.Empty;
}
