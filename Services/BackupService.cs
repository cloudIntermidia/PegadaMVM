using System.Globalization;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using PegadaMVM.Data;
using PegadaMVM.Services.Sync;
using SQLite;

namespace PegadaMVM.Services;

/// <summary>
/// "Gerar backup" da engrenagem do Login - porte de BackupBanco + LoginPageViewModel.UploadDropbox
/// (PegadaMV). O banco passa de 6 GB com fotos, entao a copia leva so a estrutura das tabelas de
/// foto, as imagens de TBT_CARACTERISTICA vao NULL, e nada e carregado inteiro na memoria.
/// </summary>
public class BackupService
{
	/// <summary>
	/// Parametro (AFV_PARAMETRO_SINCRONIZACAO) com o token do Dropbox que recebe os backups. O
	/// PegadaMV tem esse token fixo no codigo; aqui vem de Resources/Raw/DDL/segredos.sql, que fica
	/// fora do git. Sem ele = envio desligado.
	/// </summary>
	private const string ChaveToken = "TOKENBACKUPDROPBOX";
	private const string UrlDropbox = "https://content.dropboxapi.com/2/files/";

	/// <summary>O upload simples do Dropbox aceita ate 150 MB; em sessao, cada parte vai em uma chamada.</summary>
	private const int TamanhoParte = 8 * 1024 * 1024;

	private const string NomeCopia = "bkp_pegadamvm.db3";

	private static readonly HashSet<string> TabelasFoto = new(StringComparer.OrdinalIgnoreCase)
	{
		"FOTO_MARCA", "FOTO_PRODUTO", "FOTO_PRODUTO_MINI", "FOTO_PRODUTO_EXTRA", "FOTO_PRODUTO_EXTRA_CONTROLE",
	};

	private readonly DatabaseService _databaseService;
	private readonly ParametroSincronizacaoStore _parametros;

	public BackupService(DatabaseService databaseService, ParametroSincronizacaoStore parametros)
	{
		_databaseService = databaseService;
		_parametros = parametros;
	}

	public async Task<bool> EnvioConfiguradoAsync() => !string.IsNullOrWhiteSpace(await _parametros.ObterValorAsync(ChaveToken));

	/// <summary>Gera o zip na pasta de cache e devolve o caminho. Quem chama apaga com <see cref="ApagarTemporarios"/>.</summary>
	public async Task<string> GerarAsync()
	{
		await _databaseService.ObterConexaoAsync();

		return await Task.Run(() =>
		{
			ApagarTemporarios();

			var copia = Path.Combine(FileSystem.CacheDirectory, NomeCopia);
			var zip = copia + ".zip";

			CopiarSemFotos(DatabaseService.CaminhoBanco, copia);

			using (var arquivo = ZipFile.Open(zip, ZipArchiveMode.Create))
				arquivo.CreateEntryFromFile(copia, NomeCopia, CompressionLevel.Fastest);

			File.Delete(copia);
			return zip;
		});
	}

	public static void ApagarTemporarios()
	{
		foreach (var arquivo in Directory.GetFiles(FileSystem.CacheDirectory, NomeCopia + "*"))
			File.Delete(arquivo);
	}

	private static void CopiarSemFotos(string origem, string destino)
	{
		using var db = new SQLiteConnection(destino, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);

		// Banco descartavel: sem journal e sem fsync.
		db.ExecuteScalar<string>("PRAGMA journal_mode = OFF");
		db.Execute("PRAGMA synchronous = OFF");
		db.Execute("ATTACH DATABASE ? AS orig", origem);

		// Uma transacao so = foto consistente do banco, ja com o que estiver no -wal.
		db.RunInTransaction(() =>
		{
			var objetos = db.Query<ObjetoSchema>(
				"SELECT type AS Tipo, name AS Nome, sql AS Sql FROM orig.sqlite_master " +
				"WHERE sql IS NOT NULL AND name NOT LIKE 'sqlite_%'");

			foreach (var tabela in objetos.Where(o => o.Tipo == "table"))
			{
				db.Execute(tabela.Sql);

				var nome = SemPrefixo(tabela.Nome);
				if (!TabelasFoto.Contains(nome))
					db.Execute($"INSERT INTO main.\"{tabela.Nome}\" SELECT {Colunas(db, tabela.Nome, nome)} FROM orig.\"{tabela.Nome}\"");
			}

			// Indices, views e triggers depois dos dados: inserir sem indice e bem mais rapido.
			foreach (var objeto in objetos.Where(o => o.Tipo != "table"))
				db.Execute(objeto.Sql);
		});

		db.Execute("DETACH DATABASE orig");
	}

	private static string Colunas(SQLiteConnection db, string tabela, string nomeSemPrefixo)
	{
		if (!nomeSemPrefixo.Equals("CARACTERISTICA", StringComparison.OrdinalIgnoreCase))
			return "*";

		var colunas = db.QueryScalars<string>("SELECT name FROM pragma_table_info(?, 'orig')", tabela);
		return string.Join(",", colunas.Select(c => c.Equals("IMAGEM", StringComparison.OrdinalIgnoreCase) ? "NULL" : $"\"{c}\""));
	}

	private static string SemPrefixo(string tabela)
	{
		foreach (var prefixo in new[] { "TBT_", "SYNC_" })
		{
			if (tabela.StartsWith(prefixo, StringComparison.OrdinalIgnoreCase))
				return tabela[prefixo.Length..];
		}

		return tabela;
	}

	/// <summary>Envia o zip em partes; progresso recebe o percentual (0 a 100).</summary>
	public async Task<bool> EnviarAsync(string caminhoZip, IProgress<int>? progresso = null)
	{
		var token = await _parametros.ObterValorAsync(ChaveToken);
		var codUsuario = await _parametros.ObterValorAsync("CODUSUARIO");
		if (string.IsNullOrWhiteSpace(codUsuario))
			codUsuario = "0";

		var data = DateTime.Now.ToString("ddMMHmm", CultureInfo.InvariantCulture);
		var commit = new { path = $"/bkp{data}_{codUsuario}PegadaMVM.sqlite.zip", mode = "overwrite", autorename = true };

		using var cliente = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
		cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

		await using var arquivo = File.OpenRead(caminhoZip);
		var total = arquivo.Length;
		var buffer = new byte[TamanhoParte];

		var inicio = await ChamarAsync(cliente, "upload_session/start", new { close = false }, buffer, 0);
		var sessao = inicio?["session_id"]?.GetValue<string>();
		long enviado = 0;

		while (true)
		{
			var lidos = await arquivo.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false);
			var cursor = new { session_id = sessao, offset = enviado };

			if (enviado + lidos >= total)
			{
				var resultado = await ChamarAsync(cliente, "upload_session/finish", new { cursor, commit }, buffer, lidos);
				return resultado?["size"]?.GetValue<long>() > 0;
			}

			await ChamarAsync(cliente, "upload_session/append_v2", new { cursor, close = false }, buffer, lidos);
			enviado += lidos;
			progresso?.Report((int)(enviado * 100 / total));
		}
	}

	private static async Task<JsonNode?> ChamarAsync(HttpClient cliente, string operacao, object argumentos, byte[] dados, int tamanho)
	{
		using var requisicao = new HttpRequestMessage(HttpMethod.Post, UrlDropbox + operacao);
		requisicao.Headers.TryAddWithoutValidation("Dropbox-API-Arg", JsonSerializer.Serialize(argumentos));
		requisicao.Content = new ByteArrayContent(dados, 0, tamanho);
		requisicao.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

		using var resposta = await cliente.SendAsync(requisicao);
		resposta.EnsureSuccessStatusCode();

		var corpo = await resposta.Content.ReadAsStringAsync();
		return string.IsNullOrWhiteSpace(corpo) ? null : JsonNode.Parse(corpo);
	}

	private class ObjetoSchema
	{
		public string Tipo { get; set; } = string.Empty;
		public string Nome { get; set; } = string.Empty;
		public string Sql { get; set; } = string.Empty;
	}
}
