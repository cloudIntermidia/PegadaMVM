using System.Text.Encodings.Web;
using System.Text.Json;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services;

/// <summary>
/// Materiais, enderecos e envio por e-mail da aba Comunicacao. Os arquivos sao baixados na sincronizacao
/// (MarketingDownloadService); aqui so sao procurados.
/// </summary>
public class MarketingService
{
	private const string ChaveUploadUrl = "UPLOADURL";

	private static readonly JsonSerializerOptions OpcoesJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	private readonly DatabaseService _databaseService;
	private readonly ParametroSincronizacaoStore _parametros;
	private readonly SyncApiClient _syncApiClient;

	public MarketingService(DatabaseService databaseService, ParametroSincronizacaoStore parametros, SyncApiClient syncApiClient)
	{
		_databaseService = databaseService;
		_parametros = parametros;
		_syncApiClient = syncApiClient;
	}

	public async Task<List<GrupoMarketing>> BuscarAsync()
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("MKT_MARKETING_GET", "Query");
		var materiais = await conexao.QueryAsync<Marketing>(sql, parametros);
		return materiais.GroupBy(m => m.TipoMarketing).Select(g => new GrupoMarketing(g.Key, g)).ToList();
	}

	/// <summary>Endereco da rede social ou do site (URLFACEBOOK, URLSITE...). Null se nao estiver cadastrado.</summary>
	public async Task<string?> BuscarUrlAsync(string codParametro, string? codMarca)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("MKT_URL_GET", "Query", new { CodParametro = codParametro, CodMarca = codMarca });
		return await conexao.ExecuteScalarAsync<string?>(sql, parametros);
	}

	/// <summary>Null se o arquivo ainda nao foi baixado. O FTP nao padroniza maiusculas, e o iOS as diferencia.</summary>
	public static string? BuscarArquivo(string nomeArquivo) => Directory.Exists(MarketingDownloadService.PastaLocal)
		? Directory.EnumerateFiles(MarketingDownloadService.PastaLocal)
			.FirstOrDefault(c => string.Equals(Path.GetFileName(c), nomeArquivo, StringComparison.OrdinalIgnoreCase))
		: null;

	/// <summary>Quem monta e envia o e-mail e o servidor, com o arquivo que ele tem.</summary>
	public async Task<RetornoEnvio> EnviarPorEmailAsync(Marketing material, string emails)
	{
		var json = JsonSerializer.Serialize(new
		{
			PEDIDOVENDA = new { FileName = material.NomeArquivo, material.Titulo, material.Descricao, Emails = emails },
		}, OpcoesJson);

		return await _syncApiClient.EnviarMarketingAsync(await _parametros.ObterValorAsync(ChaveUploadUrl) ?? string.Empty, json);
	}
}
