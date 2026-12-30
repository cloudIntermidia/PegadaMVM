using System.Globalization;
using System.Threading;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Sincroniza uma unica tabela, bloco a bloco. Reescreve o loop equivalente do app Xamarin
/// de referencia (SincronizacaoPageViewModel.SincronizarDados), corrigindo os dois bugs que
/// causavam blocos "furados" sem nenhum erro visivel:
///
///   1) Falha de rede/timeout nunca mais e silenciosa - o SyncApiClient sempre propaga como
///      excecao (com retry automatico antes disso), em vez de retornar null.
///   2) success=false do servidor e tratado como ERRO, nao mais como "a tabela terminou".
///      So um bloco vazio com success=true e interpretado como fim legitimo dos dados.
///
/// A contagem do servidor (GetDataRowCount) serve so para a barra de progresso: em PEDIDO ela conta
/// os pedidos de todos os usuarios (468.435) e o download traz so os do usuario (161). Quem diz que
/// a tabela acabou e a pagina vazia com success=true, como no PegadaMV e no PegadaIOS.
/// </summary>
public class SyncTableRunner
{
	private readonly SyncApiClient _apiClient;
	private readonly LocalSchemaManager _schemaManager;

	public SyncTableRunner(SyncApiClient apiClient, LocalSchemaManager schemaManager)
	{
		_apiClient = apiClient;
		_schemaManager = schemaManager;
	}

	public async Task<SyncTableResult> SincronizarTabelaAsync(
		SyncTableConfig tabela,
		int codUsuario,
		string dataUltimaAtualizacao,
		IProgress<SyncProgress>? progresso,
		CancellationToken cancellationToken)
	{
		var totalEsperado = await _apiClient.BuscarContagemDaTabelaAsync(tabela.NomeTabelaServidor, 0, codUsuario, dataUltimaAtualizacao)
			.ConfigureAwait(false);

		if (totalEsperado == 0)
		{
			return SyncTableResult.SemAlteracoes(tabela);
		}

		var tamanhoBloco = Math.Max(tabela.MaxRegister, 1);
		var blocosEsperados = (int)Math.Ceiling(totalEsperado / (double)tamanhoBloco);

		var lastId = 0;
		var blocoAtual = 0;
		var schemaCriado = false;

		while (true)
		{
			cancellationToken.ThrowIfCancellationRequested();

			var bloco = await _apiClient.BuscarBlocoDeDadosAsync(tabela.NomeTabelaServidor, lastId, codUsuario, dataUltimaAtualizacao)
				.ConfigureAwait(false);

			// Cancelada durante a espera do servidor: nao grava mais nada.
			cancellationToken.ThrowIfCancellationRequested();

			if (bloco.Linhas.Count == 0)
				break; // Fim legitimo dos dados - sinalizado explicitamente pelo servidor (success=true, sem linhas).

			if (!schemaCriado)
			{
				await _schemaManager.GarantirTabelasAsync(tabela.NomeTabela, tabela.NomeTabelaCliente, bloco.Colunas).ConfigureAwait(false);
				await _schemaManager.LimparStagingAsync(tabela.NomeTabelaCliente).ConfigureAwait(false);
				schemaCriado = true;
			}

			await _schemaManager.InserirNoStagingAsync(tabela.NomeTabelaCliente, bloco.Linhas, bloco.Colunas).ConfigureAwait(false);

			var lastIdAnterior = lastId;
			lastId = ObterMaiorId(bloco.Linhas, lastId);
			blocoAtual++;

			progresso?.Report(new SyncProgress(tabela.NomeTabelaCliente, blocoAtual, Math.Max(blocosEsperados, blocoAtual)));

			// Nao para ao atingir totalEsperado: o servidor regenera tabelas como
			// ITEM_PRONTA_ENTREGA em lote e, se ela cresce durante o download, os ultimos IDs
			// ficariam de fora (IMSynchronizer processGetData, PegadaIOS). So a pagina vazia encerra
			// - ou o ID sem avancar, porque a proxima pagina seria a mesma.
			if (lastId <= lastIdAnterior)
				break;
		}

		var totalNaStaging = await _schemaManager.ContarStagingAsync(tabela.NomeTabelaCliente).ConfigureAwait(false);

		return SyncTableResult.Concluida(tabela, totalNaStaging);
	}

	private static int ObterMaiorId(IReadOnlyList<Dictionary<string, string?>> linhas, int valorAtual)
	{
		var maior = valorAtual;

		foreach (var linha in linhas)
		{
			if (linha.TryGetValue("ID", out var valor) && valor is not null && TryParseId(valor, out var id) && id > maior)
				maior = id;
		}

		return maior;
	}

	/// <summary>
	/// Tabelas onde o DataType do ID no servidor e Decimal/Double (ex: FOTO_MARCA) mandam o
	/// valor como "29.0", nao "29" - int.TryParse sozinho falha nesse formato e o cursor
	/// nunca avancava, fazendo o mesmo bloco ser buscado repetidamente para sempre.
	/// </summary>
	private static bool TryParseId(string valor, out int id)
	{
		if (int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
			return true;

		if (double.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out var valorDecimal))
		{
			id = (int)valorDecimal;
			return true;
		}

		id = 0;
		return false;
	}
}
