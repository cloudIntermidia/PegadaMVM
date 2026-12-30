using System.IO.Compression;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Fala diretamente com o backend de sincronizacao - o mesmo servidor/contrato ja usado pelo
/// app Xamarin de referencia (endpoints GetTablesConfiguration, GetDataRowCount, GetData,
/// GetCurrentDateTime). Usa um HttpClient unico, compartilhado e configurado uma vez
/// (registrado no MauiProgram), em vez de um "new HttpClient()" por chamada como no app
/// original - isso evita reabrir conexao/TLS a cada requisicao.
///
/// Nenhum metodo aqui engole excecao: qualquer falha de rede, HTTP ou de parsing sempre
/// vira uma SyncException (com retry automatico antes de desistir). Essa e a correcao central
/// do bug identificado no HttpManager do app Xamarin.
/// </summary>
public class SyncApiClient
{
	private readonly HttpClient _httpClient;
	private readonly SyncSettings _settings;

	public SyncApiClient(HttpClient httpClient, SyncSettings settings)
	{
		_httpClient = httpClient;
		_settings = settings;

		if (_httpClient.Timeout != _settings.TimeoutPorChamada)
			_httpClient.Timeout = _settings.TimeoutPorChamada;
	}

	public Task<List<SyncTableConfig>> BuscarTabelasParaSincronizarAsync(string syncType, string dataUltimaAtualizacao) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetTablesConfiguration?devicetype={_settings.DeviceType}&SyncType={syncType}",
			$"GetTablesConfiguration({syncType})",
			envelope =>
			{
				if (!envelope.IsSuccess)
					throw new SyncException("Servidor recusou GetTablesConfiguration (success=false).");

				return envelope.GetValue<List<SyncTableConfig>>("tables") ?? new List<SyncTableConfig>();
			});

	public Task<int> BuscarContagemDaTabelaAsync(string nomeTabela, int lastId, int codUsuario, string dataUltimaSincronizacao) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetDataRowCount?devicetype={_settings.DeviceType}&tablename={nomeTabela}&lastID={lastId}&userID={codUsuario}&dataUltimaSincronizacao={dataUltimaSincronizacao}",
			$"GetDataRowCount({nomeTabela})",
			envelope =>
			{
				if (!envelope.IsSuccess)
					throw new SyncException($"Servidor recusou GetDataRowCount para '{nomeTabela}' (success=false).");

				return envelope.GetInt("rowcount") ?? 0;
			});

	/// <summary>
	/// Baixa um bloco de linhas a partir de lastId. Um bloco com zero linhas e success=true
	/// significa "fim legitimo da tabela". success=false vira excecao - NUNCA e tratado
	/// como fim de tabela (esse era exatamente o bug do app Xamarin).
	/// </summary>
	public Task<SyncDataBlock> BuscarBlocoDeDadosAsync(string nomeTabela, int lastId, int codUsuario, string dataUltimaSincronizacao) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetData?devicetype={_settings.DeviceType}&tablename={nomeTabela}&lastID={lastId}&userID={codUsuario}&dataUltimaSincronizacao={dataUltimaSincronizacao}",
			$"GetData({nomeTabela}, lastID={lastId})",
			envelope =>
			{
				if (!envelope.IsSuccess)
					throw new SyncException($"Servidor recusou GetData para '{nomeTabela}' (success=false) no bloco a partir do ID {lastId}.");

				var linhas = envelope.GetRows("data");
				var colunas = envelope.GetValue<List<TableColumnInfo>>("tableinfo") ?? new List<TableColumnInfo>();

				return new SyncDataBlock(linhas, colunas);
			});

	public Task<DateTime> BuscarDataDoServidorAsync() =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetCurrentDateTime",
			"GetCurrentDateTime",
			envelope =>
			{
				var valor = envelope.GetString("currentDateTime");
				if (valor is null || !DateTime.TryParse(valor, out var data))
					throw new SyncException("Servidor nao retornou uma data valida em GetCurrentDateTime.");

				return data;
			});

	/// <summary>
	/// Primeira metade do protocolo de diff por bloco de ID (fotos): manda um bloco de ate
	/// 1000 IDs que o device ja tem localmente para uma tabela, o servidor devolve quais IDs
	/// dele nao estao nesse bloco - ou seja, o que falta baixar. "0" quando nao ha nenhum ID
	/// local ainda, e o ultimo bloco fecha com ",-1" (ver FotoSyncEngine.ListarIdsFaltantesAsync,
	/// mesma convencao do SincronizacaoPageViewModel.BuscarIdsParaDownload do app de referencia).
	/// </summary>
	public Task<BlocoIdsResult> BuscarBlocoIdsFotosAsync(string nomeTabela, string idsLocais) =>
		ExecutarPostAsync(
			$"{_settings.BaseUrl}/GetBlocosIDsFotos",
			new { devicetype = _settings.DeviceType, idslocais = idsLocais, tablename = nomeTabela },
			$"GetBlocosIDsFotos({nomeTabela})",
			envelope =>
			{
				if (!envelope.IsSuccess)
					throw new SyncException($"Servidor recusou GetBlocosIDsFotos para '{nomeTabela}' (success=false).");

				return envelope.GetValue<List<BlocoIdsResult>>("data")?.FirstOrDefault() ?? new BlocoIdsResult();
			});

	/// <summary>
	/// Segunda metade do protocolo: baixa os dados completos (incluindo a imagem em base64,
	/// coluna "IMAGEM" de tipo System.Byte[]) para uma lista especifica de IDs - mesmo
	/// envelope de resposta do GetData normal (success/data/tableinfo).
	/// </summary>
	public Task<SyncDataBlock> BuscarDadosPorIdsAsync(string nomeTabela, string idsParaBaixar) =>
		ExecutarPostAsync(
			$"{_settings.BaseUrl}/GetDataByIDs",
			new { devicetype = _settings.DeviceType, idsfordownload = idsParaBaixar, tablename = nomeTabela },
			$"GetDataByIDs({nomeTabela})",
			envelope =>
			{
				if (!envelope.IsSuccess)
					throw new SyncException($"Servidor recusou GetDataByIDs para '{nomeTabela}' (success=false).");

				var linhas = envelope.GetRows("data");
				var colunas = envelope.GetValue<List<TableColumnInfo>>("tableinfo") ?? new List<TableColumnInfo>();

				return new SyncDataBlock(linhas, colunas);
			});

	/// <summary>
	/// ServiceUtility.AutenticarNoServidor (PegadaMV). A recusa do servidor ("msg") sai do retry
	/// como resultado, e nao como excecao: repetir nao muda a resposta, e o RetryHelper trocaria a
	/// mensagem do servidor por "Falha ao executar...".
	/// </summary>
	public Task<(int CodUsuario, string? Mensagem)> AutenticarUsuarioAsync(string login, string senha) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/AuthenticateUser?devicetype={_settings.DeviceType}&user={Uri.EscapeDataString(login)}&pass={Uri.EscapeDataString(senha)}",
			"AuthenticateUser",
			envelope => (envelope.GetInt("id") ?? 0, envelope.GetInt("id") is null ? envelope.GetString("msg") : null));

	/// <summary>ServiceUtility.GetCodInstalacao (PegadaMV): o servidor reserva um codigo novo para este aparelho.</summary>
	public Task<(int CodInstalacao, string? Mensagem)> BuscarCodInstalacaoAsync(int codUsuario, string tipoAparelho, string nomeAparelho, string ip) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetInstallationID?deviceType={Uri.EscapeDataString(tipoAparelho)}&machineName={Uri.EscapeDataString(nomeAparelho)}&ip={Uri.EscapeDataString(ip)}&userCode={codUsuario}",
			"GetInstallationID",
			envelope => (envelope.GetInt("id") ?? 0, envelope.GetInt("id") is null ? envelope.GetString("msg") : null));

	/// <summary>Parametro do servidor (GetSyncParameter). Null quando ele nao esta cadastrado.</summary>
	public Task<string?> BuscarParametroAsync(string codParametro) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetSyncParameter?parametercode={codParametro}",
			$"GetSyncParameter({codParametro})",
			envelope => envelope.GetString("value"));

	/// <summary>
	/// ServiceUtility.AtualizarSituacaoComercialClientes (PegadaMV): situacao comercial atual dos clientes.
	/// Fica no servico de envio (UPLOADURL), e nao no de download. Null quando o servidor recusa.
	/// </summary>
	public Task<List<Dictionary<string, string?>>?> AtualizarSituacaoClientesAsync(string urlEnvio, IEnumerable<string> codigos) =>
		ExecutarPostAsync(
			$"{urlEnvio}/UpdateCliente",
			new { ATUALIZAR = codigos.Select(c => new { CodPessoaCliente = c }).ToList() },
			"UpdateCliente",
			envelope => envelope.IsSuccess ? envelope.GetRows("CODIGO") : null);

	/// <summary>Cadastro de cliente novo (PutCliente), em JSON puro.</summary>
	public Task<RetornoEnvio> EnviarClienteAsync(string urlEnvio, string json) => EnviarUmaVezAsync($"{urlEnvio}/PutCliente", json);

	/// <summary>Pedido (PutPedido), em JSON puro. O resultado que vale e o do ConfirmarPedidoAsync.</summary>
	public Task<RetornoEnvio> EnviarPedidoAsync(string urlEnvio, string json) => EnviarUmaVezAsync($"{urlEnvio}/PutPedido", json);

	public Task<RetornoEnvio> ConfirmarPedidoAsync(string urlEnvio, string json) => EnviarUmaVezAsync($"{urlEnvio}/CheckPedido", json);

	public Task<RetornoEnvio> EnviarDescontosAsync(string urlEnvio, string json) => EnviarUmaVezAsync($"{urlEnvio}/putEnviaDescontos", json);

	/// <summary>Pede ao servidor o envio de um material de marketing por e-mail. Esta operacao so le o JSON compactado.</summary>
	public Task<RetornoEnvio> EnviarMarketingAsync(string urlEnvio, string json) => EnviarUmaVezAsync($"{urlEnvio}/SendFileEmail", Compactar(json));

	/// <summary>Pede ao servidor a planilha do catalogo por e-mail.</summary>
	public Task<RetornoEnvio> EnviarCatalogoPlanilhaAsync(string urlEnvio, string json) => EnviarUmaVezAsync($"{urlEnvio}/PutCatalogoExcel", json);

	/// <summary>Pede ao servidor a planilha dos pedidos por e-mail. O endereco e o completo da operacao.</summary>
	public Task<RetornoEnvio> EnviarPedidoPlanilhaAsync(string url, string json) => EnviarUmaVezAsync(url, json);

	/// <summary>Carrinho como esta no servidor, com Itens e Grades (GetCarrinhoNoServidor). Null se ele nao o devolver.</summary>
	public async Task<JsonElement?> BuscarCarrinhoNoServidorAsync(string urlEnvio, string codCarrinho, int codUsuario)
	{
		var corpo = Compactar(JsonSerializer.Serialize(new { Usuario = (object?)null, Carrinho = new { CodCarrinho = codCarrinho, CodUsuario = codUsuario } }));
		using var conteudo = new ByteArrayContent(Encoding.UTF8.GetBytes(corpo));
		using var resposta = await _httpClient.PostAsync($"{urlEnvio}/GetCarrinhoNoServidor", conteudo);
		var texto = await resposta.Content.ReadAsStringAsync();

		// O servidor as vezes emenda uma pagina de erro depois do JSON.
		var html = texto.IndexOf("<html>", StringComparison.OrdinalIgnoreCase);
		if (html >= 0)
			texto = texto[..html];

		try
		{
			using var documento = JsonDocument.Parse(texto);
			return documento.RootElement.ValueKind == JsonValueKind.Object ? documento.RootElement.Clone() : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	/// <summary>
	/// Sem nova tentativa: se a resposta se perder depois de o servidor gravar, repetir duplicaria o envio. O
	/// corpo vai sem Content-Type, como o PegadaMV manda.
	/// </summary>
	private async Task<RetornoEnvio> EnviarUmaVezAsync(string url, string corpo)
	{
		using var conteudo = new ByteArrayContent(Encoding.UTF8.GetBytes(corpo));
		using var resposta = await _httpClient.PostAsync(url, conteudo);
		var texto = await resposta.Content.ReadAsStringAsync();

		SyncEnvelope envelope;
		try
		{
			// A recusa pode vir com status de erro e, mesmo assim, com o motivo no JSON.
			envelope = SyncEnvelope.Parse(texto);
		}
		catch (SyncException ex)
		{
			throw new SyncException($"HTTP {(int)resposta.StatusCode} ao chamar {url}: {ex.Message}", ex);
		}

		return new RetornoEnvio(envelope.IsSuccess, envelope.GetString("CODMENSAGEM"), envelope.GetString("CODIGO"), envelope.GetString("EXCEPTION"), envelope.GetString("SITUACAO"));
	}

	/// <summary>StringHelper.CompressString do PegadaMV: 4 bytes com o tamanho original, o gzip, e tudo em base64.</summary>
	private static string Compactar(string texto)
	{
		var bytes = Encoding.UTF8.GetBytes(texto);
		using var saida = new MemoryStream();
		saida.Write(BitConverter.GetBytes(bytes.Length));
		using (var gzip = new GZipStream(saida, CompressionMode.Compress, leaveOpen: true))
			gzip.Write(bytes);

		return Convert.ToBase64String(saida.ToArray());
	}

	private Task<T> ExecutarAsync<T>(string url, string descricaoOperacao, Func<SyncEnvelope, T> converter) =>
		ExecutarComRetryAsync(() => _httpClient.GetAsync(url), descricaoOperacao, converter);

	/// <summary>
	/// GetBlocosIDsFotos/GetDataByIDs sao operacoes WCF configuradas com WebMessageBodyStyle
	/// "Raw" (confirmado direto contra o servidor) - mandar "Content-Type: application/json"
	/// (o natural em qualquer outro client HTTP) faz o WCF tentar encaixar no formatador Json
	/// errado e devolve 400. "text/plain" e o que faz cair no caminho Raw esperado, igual o
	/// StreamContent sem content-type do HttpManager do app Xamarin de referencia acabava
	/// caindo por efeito colateral.
	/// </summary>
	private Task<T> ExecutarPostAsync<T>(string url, object corpo, string descricaoOperacao, Func<SyncEnvelope, T> converter)
	{
		var json = JsonSerializer.Serialize(corpo);

		return ExecutarComRetryAsync(
			() => _httpClient.PostAsync(url, new StringContent(json, Encoding.UTF8, "text/plain")),
			descricaoOperacao,
			converter);
	}

	private async Task<T> ExecutarComRetryAsync<T>(Func<Task<HttpResponseMessage>> enviar, string descricaoOperacao, Func<SyncEnvelope, T> converter)
	{
		if (!_settings.TemBaseUrlConfigurada)
		{
			throw new SyncException(
				"BaseUrl de sincronizacao nao configurada. Configure SyncSettings.BaseUrl (ex: no MauiProgram) " +
				"com o endereco do servidor antes de sincronizar.");
		}

		return await RetryHelper.ExecutarComRetryAsync(
			async () =>
			{
				using var resposta = await enviar();

				if (!resposta.IsSuccessStatusCode)
					throw new SyncException($"HTTP {(int)resposta.StatusCode} ao chamar {descricaoOperacao}.");

				var json = await resposta.Content.ReadAsStringAsync();
				var envelope = SyncEnvelope.Parse(json);
				return converter(envelope);
			},
			_settings.MaxTentativas,
			_settings.EsperaEntreTentativas,
			descricaoOperacao);
	}
}
