using System.Collections.Concurrent;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Baixa as tabelas de dados: a primeira sozinha, as demais em paralelo com um limite de
/// concorrencia (o PegadaMV baixa uma de cada vez).
///
/// Promocao e POR TABELA, nao tudo-ou-nada: cada tabela e promovida pra tabela real assim que
/// ELA termina com sucesso, sem esperar as outras. O desenho anterior (so promove se NENHUMA
/// tabela falhou) deixava uma unica tabela com problema jogar fora o download inteiro.
///
/// Uma tabela que o servidor recusa ou que nao fecha volta como pendente, e a rodada segue; o
/// SyncService a pede inteira na proxima vez. Ja falha de rede interrompe tudo com SyncException:
/// seguir marcaria todas as tabelas restantes como pendentes e terminaria como "sucesso".
///
/// Fotos usam outro protocolo (diff por bloco de ID) - ver FotoSyncService/FotoSyncEngine.
/// </summary>
public class SyncOrchestrator
{
	// Servidor do Pegada (GetTablesConfiguration), os mesmos do PegadaMV: I = estoque da Pronta Entrega,
	// V = demais dados (views TBT_MV_*), M = fotos. "A,E" sao as tabelas do PegadaIOS, sem os niveis.
	private const string TipoTodas = "I,V,M";
	private const string TipoExpressa = "I";

	// Sobra na configuracao do servidor: o nome passa do limite do Oracle e ela sempre da erro. A que vale e
	// a TBT_MV_CONFIG_NIVEL_IDIOMA.
	private const string TabelaInvalidaNoServidor = "TBT_MV_CONFIGURACAO_NIVEL_IDIOMA";

	private const string FiltroTabelaFoto = "FOTO_PRODUTO";
	private const string TabelaControleFotoExtra = "TBT_FOTO_PRODUTO_EXTRA_CONTROLE";

	private readonly SyncApiClient _apiClient;
	private readonly SyncTableRunner _tableRunner;
	private readonly LocalSchemaManager _schemaManager;
	private readonly SyncSettings _settings;

	public SyncOrchestrator(SyncApiClient apiClient, SyncTableRunner tableRunner, LocalSchemaManager schemaManager, SyncSettings settings)
	{
		_apiClient = apiClient;
		_tableRunner = tableRunner;
		_schemaManager = schemaManager;
		_settings = settings;
	}

	/// <summary>Tabelas de dados e de foto que o servidor manda sincronizar, na ordem dele.</summary>
	public async Task<(List<SyncTableConfig> Dados, List<SyncTableConfig> Fotos)> ObterTabelasAsync(bool expressa)
	{
		var todas = (await _apiClient.BuscarTabelasParaSincronizarAsync(expressa ? TipoExpressa : TipoTodas, string.Empty).ConfigureAwait(false))
			.Where(t => !t.NomeTabela.Equals(TabelaInvalidaNoServidor, StringComparison.OrdinalIgnoreCase))
			.OrderBy(t => t.Ordem)
			.ToList();

		todas.ForEach(t => t.AjustarNomesMV());

		return (todas.Where(t => !EhFoto(t)).ToList(), todas.Where(EhFoto).ToList());
	}

	private static bool EhFoto(SyncTableConfig tabela) =>
		tabela.NomeTabela.Contains(FiltroTabelaFoto, StringComparison.OrdinalIgnoreCase)
		&& !tabela.NomeTabela.Equals(TabelaControleFotoExtra, StringComparison.OrdinalIgnoreCase);

	/// <summary>Devolve as tabelas que ficaram pendentes (nome da tabela -> erro).</summary>
	public async Task<IReadOnlyDictionary<string, string>> SincronizarAsync(
		IReadOnlyList<SyncTableConfig> tabelas,
		int codUsuario,
		DatasSincronizacao datas,
		SyncProgressoGeral progresso,
		CancellationToken cancellationToken)
	{
		var pendentes = new ConcurrentDictionary<string, string>();
		if (tabelas.Count == 0)
			return pendentes;

		// Restos de uma sincronizacao interrompida nao podem ser promovidos junto com os dados novos.
		foreach (var tabela in tabelas)
			await _schemaManager.LimparStagingSeExistirAsync(tabela.NomeTabelaCliente).ConfigureAwait(false);

		using var interrupcao = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		SyncException? falhaDeRede = null;

		async Task SincronizarTabelaAsync(SyncTableConfig tabela)
		{
			try
			{
				var resultado = await _tableRunner.SincronizarTabelaAsync(tabela, codUsuario, datas.ParaTabela(tabela), progresso, interrupcao.Token)
					.ConfigureAwait(false);

				if (resultado.TeveDados)
					await _schemaManager.PromoverAsync(tabela).ConfigureAwait(false);

				progresso.TabelaConcluida(tabela.NomeTabelaCliente);
			}
			catch (OperationCanceledException) when (interrupcao.IsCancellationRequested)
			{
				// O motivo (usuario cancelou ou rede caiu) e tratado depois que todas pararem.
			}
			catch (SyncException ex) when (ex.FalhaDeRede)
			{
				Interlocked.CompareExchange(ref falhaDeRede, ex, null);
				interrupcao.Cancel();
			}
			catch (Exception ex)
			{
				pendentes[tabela.NomeTabela] = ex.InnerException?.Message ?? ex.Message;
				progresso.TabelaConcluida(tabela.NomeTabelaCliente);
			}
		}

		await SincronizarTabelaAsync(tabelas[0]).ConfigureAwait(false);

		await ExecutarComConcorrenciaAsync(tabelas.Skip(1), _settings.ConcorrenciaMaxima, tabela =>
			interrupcao.IsCancellationRequested ? Task.CompletedTask : SincronizarTabelaAsync(tabela)).ConfigureAwait(false);

		cancellationToken.ThrowIfCancellationRequested();

		if (falhaDeRede is not null)
			throw falhaDeRede;

		return pendentes;
	}

	private static async Task ExecutarComConcorrenciaAsync<T>(IEnumerable<T> itens, int concorrenciaMaxima, Func<T, Task> acao)
	{
		using var semaforo = new SemaphoreSlim(Math.Max(1, concorrenciaMaxima));

		var tarefas = itens.Select(async item =>
		{
			await semaforo.WaitAsync().ConfigureAwait(false);
			try
			{
				await acao(item).ConfigureAwait(false);
			}
			finally
			{
				semaforo.Release();
			}
		}).ToList();

		await Task.WhenAll(tarefas).ConfigureAwait(false);
	}
}
