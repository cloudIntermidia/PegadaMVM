using System.Globalization;
using PegadaMVM.Data;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Executa a opcao escolhida no menu de sincronizacao - porte de ExecutarSincronizacao
/// (SincronizacaoPageViewModel, PegadaMV). E o unico ponto que a tela precisa conhecer.
/// </summary>
public class SyncService
{
	private const string ChaveDataUltimaAtualizacao = "DATAULTIMAATUALIZACAO";
	private const string ChaveCodUsuario = "CODUSUARIO";
	private const string ChaveCodInstalacao = "CODINSTALACAO";

	/// <summary>Tabelas que nao fecharam na ultima sincronizacao, separadas por virgula.</summary>
	private const string ChaveTabelasPendentes = "TABELASPENDENTES";

	private static readonly TimeSpan PrazoExpressa = TimeSpan.FromHours(48);

	private readonly SyncOrchestrator _orchestrator;
	private readonly FotoSyncService _fotoSyncService;
	private readonly MarketingDownloadService _marketingDownloadService;
	private readonly AtendimentoService _atendimentoService;
	private readonly SyncApiClient _apiClient;
	private readonly ParametroSincronizacaoStore _parametros;
	private readonly SyncSettingsLoader _syncSettingsLoader;
	private readonly DatabaseService _databaseService;

	// Sincronizacao cancelada ainda termina o bloco em andamento; a proxima espera por ela em vez de
	// dividir as mesmas tabelas SYNC_.
	private readonly SemaphoreSlim _emExecucao = new(1, 1);

	public SyncService(
		SyncOrchestrator orchestrator,
		FotoSyncService fotoSyncService,
		MarketingDownloadService marketingDownloadService,
		AtendimentoService atendimentoService,
		SyncApiClient apiClient,
		ParametroSincronizacaoStore parametros,
		SyncSettingsLoader syncSettingsLoader,
		DatabaseService databaseService)
	{
		_orchestrator = orchestrator;
		_fotoSyncService = fotoSyncService;
		_marketingDownloadService = marketingDownloadService;
		_atendimentoService = atendimentoService;
		_apiClient = apiClient;
		_parametros = parametros;
		_syncSettingsLoader = syncSettingsLoader;
		_databaseService = databaseService;
	}

	/// <summary>UltimaSincronizacaoRecente (PegadaMV): "Dados(Expressa)" so e oferecida ate 48h da ultima sincronizacao.</summary>
	public async Task<bool> PermiteExpressaAsync()
	{
		var ultima = await _parametros.ObterValorAsync(ChaveDataUltimaAtualizacao).ConfigureAwait(false);
		return DateTime.TryParse(ultima, CultureInfo.InvariantCulture, DateTimeStyles.None, out var data)
			&& data + PrazoExpressa > DateTime.Now;
	}

	/// <exception cref="SyncException">A sincronizacao foi interrompida por uma falha.</exception>
	/// <exception cref="OperationCanceledException">O usuario cancelou.</exception>
	public async Task<SyncResult> ExecutarAsync(OpcaoSincronizacao opcao, Usuario usuario, IProgress<SyncProgress>? progresso, CancellationToken cancellationToken)
	{
		await _emExecucao.WaitAsync(cancellationToken).ConfigureAwait(false);
		try
		{
			await _syncSettingsLoader.GarantirCarregadoAsync().ConfigureAwait(false);

			var expressa = opcao == OpcaoSincronizacao.DadosExpressa;
			var completa = opcao == OpcaoSincronizacao.Completa;
			var baixaDados = expressa || completa || opcao == OpcaoSincronizacao.Dados;
			var baixaFotos = completa || opcao == OpcaoSincronizacao.Fotos;
			var baixaMarketing = completa || opcao == OpcaoSincronizacao.Marketing;

			var resultado = new SyncResult();

			if (baixaDados || baixaFotos)
			{
				var (tabelasDados, tabelasFoto) = await _orchestrator.ObterTabelasAsync(expressa).ConfigureAwait(false);
				var geral = new SyncProgressoGeral(progresso, (baixaDados ? tabelasDados.Count : 0) + (baixaFotos ? tabelasFoto.Count : 0));

				if (baixaDados && tabelasDados.Count > 0)
					resultado.TabelasPendentes.AddRange(await SincronizarDadosAsync(tabelasDados, usuario.CodUsuario, expressa, geral, cancellationToken).ConfigureAwait(false));

				if (baixaFotos)
					resultado.ErrosFotos.AddRange(await _fotoSyncService.SincronizarFotosAsync(tabelasFoto, geral, cancellationToken).ConfigureAwait(false));
			}

			if (baixaMarketing)
				resultado.ErrosMarketing.AddRange(await _marketingDownloadService.BaixarAsync(progresso, cancellationToken).ConfigureAwait(false));

			cancellationToken.ThrowIfCancellationRequested();
			await AjustarCarrinhosAsync(usuario).ConfigureAwait(false);

			return resultado;
		}
		finally
		{
			_emExecucao.Release();
		}
	}

	private async Task<IEnumerable<string>> SincronizarDadosAsync(
		List<SyncTableConfig> tabelas, int codUsuario, bool expressa, SyncProgressoGeral progresso, CancellationToken cancellationToken)
	{
		// Lida antes de baixar: o que mudar no servidor durante o download entra na proxima vez.
		var dataServidor = await _apiClient.BuscarDataDoServidorAsync().ConfigureAwait(false);

		var anteriores = (await _parametros.ObterValorAsync(ChaveTabelasPendentes).ConfigureAwait(false) ?? string.Empty)
			.Split(',', StringSplitOptions.RemoveEmptyEntries)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);

		var datas = new DatasSincronizacao(
			await _parametros.ObterValorAsync(ChaveDataUltimaAtualizacao).ConfigureAwait(false) is { Length: > 0 } data ? data : DatasSincronizacao.CargaCompleta,
			await ObterDataDoUsuarioAsync(codUsuario).ConfigureAwait(false),
			anteriores);

		var falhas = await _orchestrator.SincronizarAsync(tabelas, codUsuario, datas, progresso, cancellationToken).ConfigureAwait(false);

		// Sem isto a data avancaria e as alteracoes da tabela que falhou nunca mais seriam pedidas.
		anteriores.ExceptWith(tabelas.Select(t => t.NomeTabela));
		anteriores.UnionWith(falhas.Keys);
		await _parametros.SalvarValorAsync(ChaveTabelasPendentes, string.Join(",", anteriores)).ConfigureAwait(false);

		if (!expressa)
		{
			var dataGravada = DatasSincronizacao.ParaGravar(dataServidor, DateTime.Now);
			await _parametros.SalvarValorAsync(ChaveDataUltimaAtualizacao, DatasSincronizacao.Formatar(dataGravada)).ConfigureAwait(false);
			await _parametros.SalvarValorAsync(ChaveCodUsuario, codUsuario.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
			await _parametros.SalvarSincronizacaoUsuarioAsync(codUsuario, dataGravada).ConfigureAwait(false);

			// LimpaHistoricoCarrinho: o estoque novo ja vem com os carrinhos transmitidos abatidos.
			var conexao = await _databaseService.ObterConexaoAsync().ConfigureAwait(false);
			await conexao.ExecuteAsync("DELETE FROM TBT_HISTORICO_CARRINHO;").ConfigureAwait(false);
		}

		return falhas.Select(f => $"{f.Key}: {f.Value}");
	}

	/// <summary>
	/// Carga completa quando o usuario nunca sincronizou aqui ou quando a ultima sincronizacao do
	/// aparelho foi de outro usuario (UsuarioDiferenteDaUltimaSincronizacao, PegadaMV).
	/// </summary>
	private async Task<string> ObterDataDoUsuarioAsync(int codUsuario)
	{
		var usuarioDaBase = await _parametros.ObterValorAsync(ChaveCodUsuario).ConfigureAwait(false);
		if (usuarioDaBase != codUsuario.ToString(CultureInfo.InvariantCulture))
			return DatasSincronizacao.CargaCompleta;

		return await _parametros.ObterSincronizacaoUsuarioAsync(codUsuario).ConfigureAwait(false) is { } data
			? DatasSincronizacao.Formatar(data)
			: DatasSincronizacao.CargaCompleta;
	}

	/// <summary>
	/// runUpdateCarrinhosBugados + runAbreAtendimentoCarrinhosCriticados (fim da sincronizacao do
	/// PegadaIOS). Uma falha aqui nao desfaz a sincronizacao, que ja foi gravada.
	/// </summary>
	private async Task AjustarCarrinhosAsync(Usuario usuario)
	{
		try
		{
			await _atendimentoService.AtualizarCarrinhosJaTransmitidosAsync().ConfigureAwait(false);

			// Quem acabou de entrar pelo servidor so tem marca depois que TBT_PESSOA chega.
			var atualizado = await _databaseService.BuscarUsuarioPorLoginAsync(usuario.Login).ConfigureAwait(false) ?? usuario;
			var codInstalacao = await _parametros.ObterValorAsync(ChaveCodInstalacao).ConfigureAwait(false);
			await _atendimentoService.AbrirAtendimentoCarrinhosCriticadosAsync(usuario.CodUsuario, atualizado.CodMarca ?? string.Empty, codInstalacao ?? string.Empty)
				.ConfigureAwait(false);
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"[SyncService] ajuste dos carrinhos: {ex}");
		}
	}
}
