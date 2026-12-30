using System.Globalization;
using PegadaMVM.Data;
using PegadaMVM.Models;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Leitura/gravacao da AFV_PARAMETRO_SINCRONIZACAO - tabela real do app Xamarin de referencia
/// (URLs de sincronizacao, versao do sistema, credenciais de FTP, etc), ja criada e semeada
/// por Data/DatabaseInitializer.cs a partir de Resources/Raw/DDL/init.sql + data_init.sql.
/// </summary>
public class ParametroSincronizacaoStore
{
	private readonly DatabaseService _databaseService;

	public ParametroSincronizacaoStore(DatabaseService databaseService)
	{
		_databaseService = databaseService;
	}

	public async Task<string?> ObterValorAsync(string codParametro)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var parametro = await conexao.Table<ParametroSincronizacao>().Where(p => p.CodParametro == codParametro).FirstOrDefaultAsync();
		return parametro?.Valor;
	}

	/// <summary>Versao do sistema, gravada pelo script ATUALIZA_VERSAO.</summary>
	public async Task<string> ObterVersaoSistemaAsync() => await ObterValorAsync("VERSAOSISTEMA_XAM") ?? string.Empty;

	public async Task SalvarValorAsync(string codParametro, string valor)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.InsertOrReplaceAsync(new ParametroSincronizacao { CodParametro = codParametro, Valor = valor });
	}

	/// <summary>Data da ultima sincronizacao concluida por este usuario (TBT_SINCRONIZACAO_USUARIO) - null se ele nunca sincronizou neste aparelho.</summary>
	public async Task<DateTime?> ObterSincronizacaoUsuarioAsync(int codUsuario)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var valor = await conexao.ExecuteScalarAsync<string>(
			"SELECT DataUltimaSincronizacao FROM TBT_SINCRONIZACAO_USUARIO WHERE CodUsuario = ?;", codUsuario);

		return DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.None, out var data) ? data : null;
	}

	public async Task SalvarSincronizacaoUsuarioAsync(int codUsuario, DateTime data)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.ExecuteAsync(
			"INSERT OR REPLACE INTO TBT_SINCRONIZACAO_USUARIO (CodUsuario, DataUltimaSincronizacao) VALUES (?, ?);",
			codUsuario, data.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture));
	}
}
