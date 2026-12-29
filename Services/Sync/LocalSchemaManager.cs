using System.Globalization;
using System.Text;
using PegadaMVM.Data;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Cria e mantem, em tempo de execucao, as tabelas SQLite locais necessarias para sincronizar
/// - tanto a tabela real (ex: TBT_CLIENTE) quanto uma tabela de staging (SYNC_TBT_CLIENTE) onde
/// os blocos baixados ficam ate a sincronizacao inteira terminar com sucesso. As colunas vem do
/// TableColumnInfo que o proprio servidor manda a cada bloco - por isso este motor nao depende
/// de um modelo de banco escrito a mao para cada tabela do cliente.
///
/// "ID" e so um controle de sincronizacao alimentado pelo servidor (cursor de paginacao em
/// SyncTableRunner) - NAO e a chave primaria de nenhuma tabela do schema de referencia (ex: a
/// PK real de FOTO_MARCA e CodFotoMarca, a de PESSOA e CodPessoa). Por isso a chave primaria da
/// tabela local vem de PRAGMA table_info na tabela real (que ja existe, criada por
/// DatabaseInitializer a partir de DDL/init.sql) - usar ID como PK colapsava linhas distintas
/// que compartilham o mesmo valor de ID via INSERT OR REPLACE, perdendo dado de verdade.
/// </summary>
public class LocalSchemaManager
{
	private readonly DatabaseService _databaseService;

	// ConcurrentDictionary (nao HashSet) porque GarantirTabelasAsync e chamado de tabelas
	// diferentes em paralelo (SyncOrchestrator.ExecutarComConcorrenciaAsync) e, desde o
	// protocolo de fotos, tambem de varios LOTES da MESMA tabela em paralelo
	// (FotoSyncEngine) - HashSet simples nao e seguro pra escrita concorrente mesmo com
	// chaves diferentes.
	private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _tabelasJaVerificadas = new(StringComparer.OrdinalIgnoreCase);

	public LocalSchemaManager(DatabaseService databaseService)
	{
		_databaseService = databaseService;
	}

	public static string NomeTabelaStaging(string nomeTabelaCliente) => $"SYNC_{nomeTabelaCliente}";

	/// <summary>
	/// Garante que a tabela real e sua tabela de staging existam, com as colunas informadas.
	/// Idempotente dentro do processo (so recria a definicao na primeira vez que ve essa tabela).
	///
	/// nomeTabelaReal e nomeTabelaCliente sao deliberadamente parametros distintos - mesma
	/// separacao do app Xamarin de referencia (SincronizacaoRepository.SincronizarDados):
	/// a tabela promovida/real usa tabela.NomeTabela (nome que o servidor manda, ja com o
	/// prefixo real, ex: TBT_USUARIO), a staging usa "SYNC_" + tabela.NomeTabelaCliente (sem
	/// prefixo, ex: SYNC_USUARIO). Usar NomeTabelaCliente pra tabela real tambem (como antes)
	/// cria uma tabela paralela sem prefixo que o resto do app nunca le.
	/// </summary>
	public async Task GarantirTabelasAsync(string nomeTabelaReal, string nomeTabelaCliente, IReadOnlyList<TableColumnInfo> colunas)
	{
		if (_tabelasJaVerificadas.ContainsKey(nomeTabelaReal))
			return;

		if (colunas.Count == 0)
		{
			throw new SyncException(
				$"Servidor nao informou colunas (tableinfo) para a tabela '{nomeTabelaReal}' - " +
				"nao e possivel criar o schema local sem isso.");
		}

		var conexao = await _databaseService.ObterConexaoAsync();

		// Le a PK ANTES de criar a tabela real - se ela ja existe (caso normal, veio de
		// DDL/init.sql), pega a PK verdadeira; so cai no heuristico de ID se for uma tabela
		// que o servidor mandou mas que nao faz parte do schema conhecido ainda.
		var colunasChavePrimaria = await ObterColunasChavePrimariaAsync(conexao, nomeTabelaReal);
		var definicaoColunas = MontarDefinicaoColunas(colunas, colunasChavePrimaria);

		await conexao.ExecuteAsync($"CREATE TABLE IF NOT EXISTS {nomeTabelaReal} ({definicaoColunas});");
		await conexao.ExecuteAsync($"CREATE TABLE IF NOT EXISTS {NomeTabelaStaging(nomeTabelaCliente)} ({definicaoColunas});");

		await AdicionarColunasFaltantesAsync(conexao, nomeTabelaReal, colunas);
		await AdicionarColunasFaltantesAsync(conexao, NomeTabelaStaging(nomeTabelaCliente), colunas);

		_tabelasJaVerificadas[nomeTabelaReal] = true;
	}

	/// <summary>
	/// O servidor ganha colunas antes do DDL do app (ex: INDESTOQUEAVULSO em ITEM_PRONTA_ENTREGA): sem
	/// isto o INSERT falha com "has no column named" e a tabela inteira fica sem sincronizar.
	/// </summary>
	private static async Task AdicionarColunasFaltantesAsync(SQLite.SQLiteAsyncConnection conexao, string nomeTabela, IReadOnlyList<TableColumnInfo> colunas)
	{
		var existentes = (await conexao.QueryAsync<ColunaInfo>($"PRAGMA table_info({nomeTabela});"))
			.Select(c => c.name).ToHashSet(StringComparer.OrdinalIgnoreCase);

		foreach (var coluna in colunas.Where(c => !existentes.Contains(c.ColumnName)))
			await conexao.ExecuteAsync($"ALTER TABLE {nomeTabela} ADD COLUMN [{coluna.ColumnName}] {MapearTipoSqlite(coluna.DataType)};");
	}

	private static async Task<HashSet<string>> ObterColunasChavePrimariaAsync(SQLite.SQLiteAsyncConnection conexao, string nomeTabela)
	{
		var colunas = await conexao.QueryAsync<ColunaInfo>($"PRAGMA table_info({nomeTabela});");
		var chaves = colunas.Where(c => c.pk > 0).Select(c => c.name).ToHashSet(StringComparer.OrdinalIgnoreCase);

		return chaves.Count > 0 ? chaves : new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ID" };
	}

	// PRAGMA table_info retorna (cid, name, type, notnull, dflt_value, pk); sqlite-net casa
	// colunas do resultado com propriedades publicas pelo nome, entao so precisamos das que
	// interessam aqui (type e usado pelo auto-reparo de coluna faltante em PromoverTodasAsync).
	private class ColunaInfo
	{
		public string name { get; set; } = string.Empty;
		public string type { get; set; } = "TEXT";
		public int pk { get; set; }
	}

	public async Task LimparStagingAsync(string nomeTabelaCliente)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.ExecuteAsync($"DELETE FROM {NomeTabelaStaging(nomeTabelaCliente)};");
	}

	/// <summary>
	/// Conta as linhas realmente presentes na staging apos o INSERT OR REPLACE por ID
	/// (ver InserirNoStagingAsync). E a contagem que importa para validar o fechamento de
	/// uma tabela - paginas que se sobrepoem (cursor por ID que nao avanca de forma limpa
	/// em tabelas onde ID e nulo/nao-unico) inflam a soma bruta de linhas por bloco sem
	/// inflar essa contagem, ja que a sobreposicao vira sobrescrita, nao linha nova.
	/// </summary>
	public async Task<int> ContarStagingAsync(string nomeTabelaCliente)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		return await conexao.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {NomeTabelaStaging(nomeTabelaCliente)};");
	}

	/// <summary>Igual a LimparStagingAsync, para tabela que pode ainda nao existir neste banco.</summary>
	public async Task LimparStagingSeExistirAsync(string nomeTabelaCliente)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var existe = await conexao.ExecuteScalarAsync<int>(
			"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = ?;", NomeTabelaStaging(nomeTabelaCliente)) > 0;

		if (existe)
			await LimparStagingAsync(nomeTabelaCliente);
	}

	/// <summary>
	/// Quantas linhas a tabela REAL (nao a staging) ja tem - usada pelo protocolo de fotos
	/// (FotoSyncEngine) para decidir em quantos blocos de 1000 IDs percorrer o que ja existe
	/// localmente antes de perguntar ao servidor o que falta. Sem SeExistir aqui creditava erro
	/// achando que a tabela ainda nao existe: TBT_FOTO_PRODUTO ja vem criada pelo DDL/init.sql.
	/// </summary>
	public async Task<int> ContarLinhasSeExistirAsync(string nomeTabelaReal)
	{
		var conexao = await _databaseService.ObterConexaoAsync();

		var existe = await conexao.ExecuteScalarAsync<int>(
			"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = ?;", nomeTabelaReal) > 0;

		return existe ? await conexao.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {nomeTabelaReal};") : 0;
	}

	/// <summary>
	/// Ate 1000 IDs da tabela REAL a partir de primeiroId, em ordem - o "bloco local" que o
	/// protocolo de fotos manda pro servidor comparar (GetBlocosIDsFotos). Mesma consulta do
	/// GetIdsPorBloco do app Xamarin de referencia.
	/// </summary>
	public async Task<List<int>> ListarIdsAsync(string nomeTabelaReal, int primeiroId, int limite)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		return await conexao.QueryScalarsAsync<int>(
			$"SELECT CAST(ID AS INTEGER) FROM {nomeTabelaReal} WHERE CAST(ID AS INTEGER) >= ? ORDER BY CAST(ID AS INTEGER) LIMIT ?;",
			primeiroId, limite);
	}

	/// <summary>
	/// Grava um bloco inteiro na tabela de staging dentro de uma unica transacao (o app Xamarin
	/// de referencia grava uma linha por vez sem transacao explicita por bloco - agrupar assim
	/// e bem mais rapido no SQLite, alem de manter o bloco inteiro atomico).
	/// </summary>
	public Task InserirNoStagingAsync(string nomeTabelaCliente, IReadOnlyList<Dictionary<string, string?>> linhas, IReadOnlyList<TableColumnInfo> colunas) =>
		InserirLinhasAsync(NomeTabelaStaging(nomeTabelaCliente), linhas, colunas);

	/// <summary>
	/// Grava um bloco direto na tabela REAL, sem passar por staging/promocao - usada pelo
	/// protocolo de fotos (FotoSyncEngine), onde cada bloco ja vem endereçado por ID
	/// especifico (nao e um cursor de paginacao que pode se sobrepor com outro em andamento),
	/// entao gravar direto e tao seguro quanto staging+promover e permite baixar varios blocos
	/// em paralelo sem eles disputarem a MESMA tabela de staging.
	/// </summary>
	public Task GravarDiretoAsync(string nomeTabelaReal, IReadOnlyList<Dictionary<string, string?>> linhas, IReadOnlyList<TableColumnInfo> colunas) =>
		InserirLinhasAsync(nomeTabelaReal, linhas, colunas);

	private async Task InserirLinhasAsync(string nomeTabelaDestino, IReadOnlyList<Dictionary<string, string?>> linhas, IReadOnlyList<TableColumnInfo> colunas)
	{
		if (linhas.Count == 0)
			return;

		var nomesColunas = colunas.Select(c => c.ColumnName).ToList();
		var tipoPorColuna = colunas.ToDictionary(c => c.ColumnName, c => c.DataType, StringComparer.OrdinalIgnoreCase);

		var listaColunasSql = string.Join(", ", nomesColunas.Select(c => $"[{c}]"));
		var placeholders = string.Join(", ", nomesColunas.Select(_ => "?"));
		var sql = $"INSERT OR REPLACE INTO {nomeTabelaDestino} ({listaColunasSql}) VALUES ({placeholders});";

		var conexao = await _databaseService.ObterConexaoAsync();

		await conexao.RunInTransactionAsync(connection =>
		{
			foreach (var linha in linhas)
			{
				var valores = nomesColunas
					.Select(nomeColuna => ConverterValor(
						linha.TryGetValue(nomeColuna, out var valorBruto) ? valorBruto : null,
						tipoPorColuna.TryGetValue(nomeColuna, out var tipo) ? tipo : "System.String"))
					.ToArray();

				connection.Execute(sql, valores);
			}
		});
	}

	/// <summary>
	/// Promove a tabela de staging para a tabela real numa unica transacao, com as regras de
	/// CopiarSyncParaTabelas (SincronizacaoRepository, PegadaMV).
	/// </summary>
	public async Task PromoverAsync(SyncTableConfig tabela)
	{
		var nomeReal = tabela.NomeTabela;
		var nomeStaging = NomeTabelaStaging(tabela.NomeTabelaCliente);
		var conexao = await _databaseService.ObterConexaoAsync();

		await conexao.RunInTransactionAsync(connection =>
		{
			var colunasStaging = connection.Query<ColunaInfo>($"PRAGMA table_info({nomeStaging});").ToList();
			var colunasReal = connection.Query<ColunaInfo>($"PRAGMA table_info({nomeReal});").Select(c => c.name).ToHashSet(StringComparer.OrdinalIgnoreCase);

			// Coluna que so existe na SYNC_ do DDL tambem entra na real, em vez de derrubar o INSERT.
			foreach (var colunaFaltante in colunasStaging.Where(c => !colunasReal.Contains(c.name)))
				connection.Execute($"ALTER TABLE {nomeReal} ADD COLUMN [{colunaFaltante.name}] {colunaFaltante.type};");

			if (MontarExclusao(tabela, nomeStaging) is { } exclusao)
				connection.Execute(exclusao);

			// Carrinho em digitacao neste aparelho (situacao 1) nao e sobrescrito pelo servidor.
			var filtro = EhTabelaDeCarrinho(nomeReal)
				? $" WHERE NOT EXISTS (SELECT 1 FROM TBT_CARRINHO C WHERE C.CodCarrinho = {nomeStaging}.CodCarrinho AND C.CodSituacaoPedido = '1')"
				: string.Empty;

			var listaColunas = string.Join(", ", colunasStaging.Select(c => $"[{c.name}]"));

			connection.Execute($"INSERT OR REPLACE INTO {nomeReal} ({listaColunas}) SELECT {listaColunas} FROM {nomeStaging}{filtro};");

			// Ja copiado: CARACTERISTICA traz 1,3 GB de imagens, que ficariam em dobro no aparelho.
			connection.Execute($"DELETE FROM {nomeStaging};");
		});
	}

	/// <summary>
	/// O que sai da tabela real antes de entrarem os dados novos. Sem isto, numa tabela de carga
	/// completa (ITEM_PRONTA_ENTREGA, NIVEL_ATRIBUTO), o que o servidor deixou de mandar continuaria
	/// aparecendo - estoque ja vendido, por exemplo.
	/// </summary>
	private static string? MontarExclusao(SyncTableConfig tabela, string nomeStaging)
	{
		if (tabela.TipoAcaoTabela == DatasSincronizacao.AcaoCargaCompleta)
		{
			// Cliente em situacao 50 so existe neste aparelho: a marca dele nao vem do servidor.
			var preservar = tabela.NomeTabela.Equals("TBT_MARCA_CLIENTE", StringComparison.OrdinalIgnoreCase)
				? " AND NOT EXISTS (SELECT 1 FROM TBT_CLIENTE C WHERE C.CodPessoaCliente = TBT_MARCA_CLIENTE.CodPessoaCliente AND C.CodSituacaoCliente = '50')"
				: string.Empty;

			return $"DELETE FROM {tabela.NomeTabela} WHERE EXISTS (SELECT 1 FROM {nomeStaging}){preservar};";
		}

		if (tabela.NomeTabela.Equals("TBT_ITEM_CARRINHO", StringComparison.OrdinalIgnoreCase))
		{
			return $"DELETE FROM TBT_ITEM_CARRINHO WHERE EXISTS (SELECT 1 FROM {nomeStaging} S WHERE S.CodCarrinho = TBT_ITEM_CARRINHO.CodCarrinho) " +
				"AND EXISTS (SELECT 1 FROM TBT_CARRINHO C WHERE C.CodCarrinho = TBT_ITEM_CARRINHO.CodCarrinho AND C.CodSituacaoPedido IN ('5', '91'));";
		}

		return null;
	}

	private static bool EhTabelaDeCarrinho(string nomeTabela) =>
		nomeTabela.ToUpperInvariant() is "TBT_CARRINHO" or "TBT_ITEM_CARRINHO" or "TBT_GRADE_ITEM_CARRINHO";

	private static string MontarDefinicaoColunas(IReadOnlyList<TableColumnInfo> colunas, ISet<string> colunasChavePrimaria)
	{
		var sb = new StringBuilder();
		var colunasChaveEncontradas = new List<string>();

		foreach (var coluna in colunas)
		{
			if (sb.Length > 0)
				sb.Append(", ");

			var tipoSqlite = MapearTipoSqlite(coluna.DataType);
			sb.Append($"[{coluna.ColumnName}] {tipoSqlite}");

			if (colunasChavePrimaria.Contains(coluna.ColumnName))
				colunasChaveEncontradas.Add(coluna.ColumnName);
		}

		// So declara PRIMARY KEY se o servidor realmente mandou a(s) coluna(s) da chave real
		// neste bloco - sem isso a tabela fica sem PK (permite duplicata temporaria em vez de
		// arriscar colapsar linhas distintas por uma PK errada).
		if (colunasChaveEncontradas.Count > 0)
			sb.Append($", PRIMARY KEY ({string.Join(", ", colunasChaveEncontradas.Select(c => $"[{c}]"))})");

		return sb.ToString();
	}

	/// <summary>
	/// Mapeia o "System.X" que o servidor manda para o tipo de armazenamento do SQLite.
	/// O SQLite e dinamicamente tipado (type affinity) - isso e mais uma dica do que uma
	/// restricao rigida, mas ajuda em comparacoes e ordenacao corretas.
	/// </summary>
	private static string MapearTipoSqlite(string dataType) => dataType switch
	{
		"System.Int16" or "System.Int32" or "System.Int64" or "System.Boolean" => "INTEGER",
		"System.Decimal" or "System.Double" or "System.Single" or "System.Float" => "REAL",
		"System.Byte[]" => "BLOB",
		_ => "TEXT",
	};

	private static object? ConverterValor(string? valorBruto, string dataType)
	{
		if (valorBruto is null)
			return null;

		try
		{
			return dataType switch
			{
				"System.Int16" or "System.Int32" => int.Parse(valorBruto, CultureInfo.InvariantCulture),
				"System.Int64" => long.Parse(valorBruto, CultureInfo.InvariantCulture),
				"System.Boolean" => valorBruto is "1" or "true" or "True",
				// Nao e so um valor numerico de exibicao - colunas "codigo" (ex: TBT_NIVEL.CodNivel)
				// que participam de JOIN/WHERE em outras tabelas tambem passam por aqui. O servidor
				// as vezes reporta System.Decimal para uma dessas colunas em uma tabela (a coluna de
				// origem no SQL Server e numeric) e System.String/Int32 para a MESMA coluna logica em
				// outra tabela - decimal.ToString() preserva a escala do valor original ("1.0"), o
				// que nao bate mais com o "1" (texto puro) gravado na outra tabela, quebrando
				// silenciosamente qualquer JOIN entre elas. Formato "0.###..." descarta zeros/ponto
				// decimal insignificantes, preservando ainda assim decimais de verdade (precos etc).
				"System.Decimal" => decimal.Parse(valorBruto.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture)
					.ToString("0.###################", CultureInfo.InvariantCulture),
				"System.Double" or "System.Single" or "System.Float" => double.Parse(valorBruto.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture),
				"System.DateTime" => DateTime.Parse(valorBruto, CultureInfo.InvariantCulture).ToString("yyyy-MM-ddTHH:mm:ss"),
				// Colunas de imagem (FOTO_MARCA/FOTO_PRODUTO/FOTO_PRODUTO_MINI...) chegam como
				// texto base64 dentro do JSON - sem decodificar aqui, o valor vira TEXT no
				// SQLite (sqlite-net faz sqlite3_bind_text pra string), nao BLOB de verdade,
				// e ExecuteScalarAsync<byte[]> nunca consegue ler de volta.
				"System.Byte[]" => Convert.FromBase64String(valorBruto),
				_ => valorBruto,
			};
		}
		catch (FormatException)
		{
			// Valor nao bate com o tipo declarado pelo servidor - guarda como texto em vez
			// de derrubar o bloco inteiro por causa de um unico campo malformado.
			return valorBruto;
		}
	}
}
