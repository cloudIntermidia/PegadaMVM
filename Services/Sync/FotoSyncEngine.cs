using System.Threading;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Sincroniza uma tabela de foto (TBT_FOTO_PRODUTO/TBT_FOTO_PRODUTO_EXTRA) usando o protocolo
/// de diff por bloco de ID do app Xamarin de referencia (SincronizacaoPageViewModel.
/// BuscarIdsParaDownload/BaixarFotosPorId): manda o que ja tem localmente em blocos de ate
/// 1000 IDs, o servidor devolve so o que falta (GetBlocosIDsFotos), e baixa o que falta em
/// lotes do tamanho que o servidor configurou pra tabela (GetDataByIDs) - confirmado direto
/// contra o servidor real: 50 fotos por lote pra TBT_FOTO_PRODUTO, 5 pra
/// TBT_FOTO_PRODUTO_EXTRA. Percorrer so as diferencas em vez de baixar tudo de novo a cada
/// sincronizacao e a parte boa do design original que vale a pena manter.
///
/// Os lotes sao baixados em PARALELO (ate SyncSettings.ConcorrenciaMaxima de uma vez - mesmo
/// limite que o resto do motor generico usa entre tabelas) - a referencia baixa um lote de
/// cada vez, o que deixa a primeira sincronizacao de fotos de um device novo (dezenas de
/// milhares de fotos, centenas de lotes) bem mais lenta do que precisa ser, ja que o gargalo
/// real e rede/servidor, nao CPU local.
///
/// Duas correcoes deliberadas sobre o app de referencia (mesmos bugs documentados desde a
/// Fase 2): cada lote e gravado direto na tabela real dentro de uma transacao (a referencia
/// grava uma linha JSON de cada vez, sem transacao nenhuma - ver LocalSchemaManager.
/// GravarDiretoAsync) e um lote que falha so fica de fora desta rodada, tentado de novo na
/// proxima sincronizacao (a referencia so loga o erro e perde aquele lote para sempre). Grava
/// direto na tabela real (nao staging+promover) de proposito: cada lote ja vem endereçado por
/// ID especifico do servidor, sem risco de sobreposicao com outro lote em andamento - e o que
/// permite baixar varios lotes ao mesmo tempo sem eles disputarem uma unica tabela de staging.
/// </summary>
public class FotoSyncEngine
{
	private const int TamanhoBlocoIdsLocais = 1000;

	private readonly SyncApiClient _apiClient;
	private readonly LocalSchemaManager _schemaManager;
	private readonly SyncSettings _settings;

	public FotoSyncEngine(SyncApiClient apiClient, LocalSchemaManager schemaManager, SyncSettings settings)
	{
		_apiClient = apiClient;
		_schemaManager = schemaManager;
		_settings = settings;
	}

	public async Task<FotoSyncResult> SincronizarAsync(SyncTableConfig tabela, IProgress<SyncProgress>? progresso, CancellationToken cancellationToken)
	{
		var idsFaltando = await ListarIdsFaltantesAsync(tabela, cancellationToken).ConfigureAwait(false);

		int total = idsFaltando.Count;
		int tamanhoLote = Math.Max(tabela.MaxRegister, 1);

		var lotes = new List<List<int>>();
		for (int inicio = 0; inicio < total; inicio += tamanhoLote)
			lotes.Add(idsFaltando.GetRange(inicio, Math.Min(tamanhoLote, total - inicio)));

		int baixadas = 0;
		int falhas = 0;
		int processadas = 0;

		await ExecutarComConcorrenciaAsync(lotes, _settings.ConcorrenciaMaxima, async lote =>
		{
			cancellationToken.ThrowIfCancellationRequested();

			try
			{
				var bloco = await _apiClient.BuscarDadosPorIdsAsync(tabela.NomeTabelaServidor, string.Join(",", lote)).ConfigureAwait(false);

				if (bloco.Linhas.Count > 0)
				{
					await _schemaManager.GarantirTabelasAsync(tabela.NomeTabela, tabela.NomeTabelaCliente, bloco.Colunas).ConfigureAwait(false);
					await _schemaManager.GravarDiretoAsync(tabela.NomeTabela, bloco.Linhas, bloco.Colunas).ConfigureAwait(false);
					Interlocked.Add(ref baixadas, bloco.Linhas.Count);
				}
			}
			catch (Exception)
			{
				Interlocked.Add(ref falhas, lote.Count);

				// Sem rede os lotes seguintes so repetiriam a espera das tentativas, um por um.
				if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
					throw;
			}

			int concluidas = Interlocked.Increment(ref processadas);
			progresso?.Report(new SyncProgress(tabela.NomeTabelaCliente, concluidas, lotes.Count));
		}).ConfigureAwait(false);

		return new FotoSyncResult(tabela.NomeTabelaCliente, total, baixadas, falhas);
	}

	/// <summary>
	/// Porta de BuscarIdsParaDownload do app de referencia: percorre o que ja existe
	/// localmente em blocos de 1000 IDs, perguntando ao servidor pra cada bloco "o que voce
	/// tem que eu nao tenho nesse intervalo" via GetBlocosIDsFotos. Sequencial de proposito
	/// (cada iteracao depende do maior ID retornado pela anterior para avancar o cursor).
	/// </summary>
	private async Task<List<int>> ListarIdsFaltantesAsync(SyncTableConfig tabela, CancellationToken cancellationToken)
	{
		var idsFaltando = new List<int>();

		int totalLocal = await _schemaManager.ContarLinhasSeExistirAsync(tabela.NomeTabela).ConfigureAwait(false);
		int iteracoes = Math.Max(1, (int)Math.Ceiling(totalLocal / (double)TamanhoBlocoIdsLocais));
		int primeiroId = 0;

		for (int i = 0; i < iteracoes; i++)
		{
			cancellationToken.ThrowIfCancellationRequested();

			var idsLocais = await _schemaManager.ListarIdsAsync(tabela.NomeTabela, primeiroId, TamanhoBlocoIdsLocais).ConfigureAwait(false);
			primeiroId = idsLocais.Count > 0 ? idsLocais[^1] - 1 : 0;

			var listaIdsLocais = idsLocais.Count > 0 ? string.Join(",", idsLocais) : "0";
			if (i == iteracoes - 1)
				listaIdsLocais += ",-1";

			var resultado = await _apiClient.BuscarBlocoIdsFotosAsync(tabela.NomeTabelaServidor, listaIdsLocais).ConfigureAwait(false);

			if (resultado.RowCount > 0 && !string.IsNullOrWhiteSpace(resultado.Ids))
			{
				foreach (var idTexto in resultado.Ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
				{
					if (int.TryParse(idTexto, out var id))
						idsFaltando.Add(id);
				}
			}
		}

		return idsFaltando;
	}

	private static async Task ExecutarComConcorrenciaAsync<T>(IReadOnlyList<T> itens, int concorrenciaMaxima, Func<T, Task> acao)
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
		});

		await Task.WhenAll(tarefas).ConfigureAwait(false);
	}
}
