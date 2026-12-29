using PegadaMVM.Data;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>
/// "Limpar Fotos" e "Limpar Dados" da engrenagem do Login - porte de InicializacaoBanco
/// (LimparFotos/LimparDados/LimparSinc) do PegadaMV. O backup fica em BackupService.
/// </summary>
public class ManutencaoLocalService
{
	private static readonly string[] TabelasFoto =
	{
		"FOTO_MARCA", "FOTO_PRODUTO", "FOTO_PRODUTO_MINI", "FOTO_PRODUTO_EXTRA", "FOTO_PRODUTO_EXTRA_CONTROLE",
	};

	private const string DataInicialPadrao = "2000-01-01T00:00:00";

	private readonly DatabaseService _databaseService;
	private readonly ParametroSincronizacaoStore _parametros;

	public ManutencaoLocalService(DatabaseService databaseService, ParametroSincronizacaoStore parametros)
	{
		_databaseService = databaseService;
		_parametros = parametros;
	}

	public async Task LimparFotosAsync()
	{
		var tabelas = TabelasFoto.SelectMany(t => new[] { $"SYNC_{t}", $"TBT_{t}" });
		await ApagarAsync((await ListarTabelasAsync()).Intersect(tabelas, StringComparer.OrdinalIgnoreCase));
	}

	/// <summary>
	/// Apaga todas as TBT_* menos as de foto - inclusive usuarios, atendimentos e carrinhos - e volta
	/// ao estado de instalacao nova: o proximo login e feito no servidor e recebe outro codigo de
	/// instalacao (com o mesmo codigo, a numeracao recomecaria repetindo codigos ja transmitidos).
	/// </summary>
	public async Task LimparDadosAsync()
	{
		await ApagarAsync((await ListarTabelasAsync()).Where(t =>
			t.StartsWith("TBT_", StringComparison.OrdinalIgnoreCase) && !t.Contains("FOTO", StringComparison.OrdinalIgnoreCase)));

		await _parametros.SalvarValorAsync("DATAULTIMAATUALIZACAO", DataInicialPadrao);
		await _parametros.SalvarValorAsync("CODUSUARIO", string.Empty);
		await _parametros.SalvarValorAsync("CODINSTALACAO", string.Empty);
	}

	private async Task<List<string>> ListarTabelasAsync()
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		return await conexao.QueryScalarsAsync<string>("SELECT name FROM sqlite_master WHERE type = 'table';");
	}

	private async Task ApagarAsync(IEnumerable<string> tabelas)
	{
		var lista = tabelas.ToList();
		var conexao = await _databaseService.ObterConexaoAsync();

		await conexao.RunInTransactionAsync(c =>
		{
			foreach (var tabela in lista)
				c.Execute($"DELETE FROM \"{tabela}\";");
		});
	}
}
