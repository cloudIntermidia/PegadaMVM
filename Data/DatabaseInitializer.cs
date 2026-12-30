using SQLite;

namespace PegadaMVM.Data;

/// <summary>
/// Cria o schema inicial do banco e semeia os parametros de sincronizacao, mesma sequencia do
/// Xamarin real (Pegada.Core/InicializaBancoExtends.Init(): base.Init() + DataInit()):
///   1) Resources/Raw/DDL/init.sql - schema (TBT_x/SYNC_x/AFV_PARAMETRO_SINCRONIZACAO).
///   2) Resources/Raw/DDL/data_init.sql - popula AFV_PARAMETRO_SINCRONIZACAO com as URLs de
///      upload/download, credenciais do FTP de Marketing, etc. - e daqui que o resto do app
///      vai ler pra falar com o servidor, nao de valor hardcoded no codigo.
/// Esses dois so rodam uma vez, na primeira abertura do banco. A cada abertura:
///   - Resources/Raw/DDL/atualizacoes.sql e as colunas de AtualizarSchemaAsync - o que entrou no schema
///     depois da primeira versao, para alcancar tambem os bancos que ja existem.
///   3) Resources/Raw/DDL/segredos.sql - credenciais (token do backup), se o arquivo existir. Ele
///      fica fora do git porque o repositorio e publico; copiar para cada maquina que compila.
///   4) Resources/Raw/ALTERACOES/ATUALIZA_VERSAO - grava a versao do sistema em VERSAOSISTEMA_XAM, como no
///      PegadaMV. E o unico lugar para trocar a versao; a do csproj e so a da loja.
/// </summary>
public class DatabaseInitializer
{
	private const string ScriptSegredos = "DDL/segredos.sql";
	private const string ScriptVersao = "ALTERACOES/ATUALIZA_VERSAO";
	private const string TabelaMarcadora = "TBT_USUARIO";

	private const string DownloadUrlAntiga = "http://externo.pegada.com.br:1234/Pegada_download/export.svc";
	private const string DownloadUrlAtual = "http://externo.pegada.com.br:1234/WSIpad/Export.svc";
	private const string UploadUrlAntiga = "http://externo.pegada.com.br:1234/Pegada_upload/Service.svc";
	private const string UploadUrlAtual = "http://externo.pegada.com.br:1234/WSGenerico/Service.svc";

	/// <summary>Usadas pelo cadastro e pela transmissao de cliente; o servidor cria so as que envia.</summary>
	private static readonly (string Tabela, string Coluna, string Tipo)[] ColunasCadastroCliente =
	[
		("CLIENTE", "CodPais", "TEXT"), ("CLIENTE", "CodClienteCobranca", "TEXT"), ("CLIENTE", "IntFatAntecipado", "TEXT"),
		("CLIENTE", "Suframa", "TEXT"), ("CLIENTE", "DataValidadeSuframa", "TEXT"), ("CLIENTE", "CodigoBanco", "TEXT"),
		("CLIENTE", "NomeBanco", "TEXT"), ("CLIENTE", "CodigoAgencia", "TEXT"), ("CLIENTE", "DigitoAgencia", "TEXT"),
		("CLIENTE", "ContaCorrente", "TEXT"), ("CLIENTE", "DigitoConta", "TEXT"), ("CLIENTE", "NomeTitularConta", "TEXT"),
		("CLIENTE", "TipoChavePix", "TEXT"), ("CLIENTE", "ChavePix", "TEXT"), ("CLIENTE", "Markup", "NUMERIC(10,2)"),
		("CLIENTE", "Homepage", "TEXT"), ("CLIENTE", "IndFaturaContaOrdem", "TEXT"), ("CLIENTE", "CodClienteEntrega", "TEXT"),
		("CLIENTE", "CompraPrecoLiquido", "INT"), ("CLIENTE", "LimiteCreditoGrupo", "REAL"), ("CLIENTE", "LimiteTotal", "REAL"),
		("CLIENTE", "LimiteFaturamento", "REAL"),
		("CONTATO", "CopiaPedido", "INT"), ("CONTATO", "CopiaBoleto", "INT"), ("CONTATO", "IndExcluido", "INT"),
		("CONTATO", "IndEditado", "INT"), ("CONTATO", "AlertaPagamento", "TEXT"), ("CONTATO", "AlertaVencimento", "TEXT"),
		("CONTATO", "RecebeMarketing", "TEXT"),
		("MUNICIPIO", "CodPais", "TEXT"), ("MUNICIPIO", "DescricaoUF", "TEXT"), ("MUNICIPIO", "IndAtivo", "INT"),
	];

	private readonly SQLiteAsyncConnection _conexao;

	public DatabaseInitializer(SQLiteAsyncConnection conexao)
	{
		_conexao = conexao;
	}

	public async Task InicializarAsync()
	{
		if (!await TabelaExisteAsync(TabelaMarcadora))
		{
			await ExecutarScriptAsync("DDL/init.sql");
			await ExecutarScriptAsync("DDL/data_init.sql");
		}

		await AtualizarSchemaAsync();
		await MigrarServidoresAsync();

		if (await FileSystem.AppPackageFileExistsAsync(ScriptSegredos))
			await ExecutarScriptAsync(ScriptSegredos);

		await ExecutarScriptAsync(ScriptVersao);
	}

	public async Task<bool> TabelaExisteAsync(string tabela) =>
		await _conexao.ExecuteScalarAsync<int>(
			"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = ?;", tabela) > 0;

	private async Task AtualizarSchemaAsync()
	{
		// As colunas vem antes: ha indice no script que usa IndEstoqueAvulso.
		await GarantirColunaAsync("TBT_ITEM_PRONTA_ENTREGA", "IndEstoqueAvulso", "INT");
		await GarantirColunaAsync("SYNC_ITEM_PRONTA_ENTREGA", "IndEstoqueAvulso", "INT");

		// Esconde a comissao dos itens do pedido; os bancos antigos nao tem.
		await GarantirColunaAsync("TBT_USUARIO", "IndControleComissao", "INT");
		await GarantirColunaAsync("SYNC_USUARIO", "IndControleComissao", "INT");

		// Usada na lista de prepostos; o servidor pode nao enviar.
		await GarantirColunaAsync("TBT_MARCA_CLIENTE", "IndAtivo", "INT");
		await GarantirColunaAsync("SYNC_MARCA_CLIENTE", "IndAtivo", "INT");

		// Preenchida por "Atualizar Selecionados" (Novo Atendimento) e exibida nas informacoes do cliente.
		await GarantirColunaAsync("TBT_CLIENTE", "UltimaAtualizacao", "VARCHAR(50)");
		await GarantirColunaAsync("SYNC_CLIENTE", "UltimaAtualizacao", "VARCHAR(50)");

		foreach (var (tabela, coluna, tipo) in ColunasCadastroCliente)
		{
			await GarantirColunaAsync($"TBT_{tabela}", coluna, tipo);
			await GarantirColunaAsync($"SYNC_{tabela}", coluna, tipo);
		}

		// Clientes marcados no atendimento de grupo, e campos do item gravados so pelo aplicativo.
		await GarantirColunaAsync("TBT_ATENDIMENTO_CLIENTE", "IndChecked", "INT");
		await GarantirColunaAsync("TBT_ITEM_CARRINHO", "IndPrecoEditado", "INT");
		await GarantirColunaAsync("TBT_ITEM_CARRINHO", "CodFabrica", "VARCHAR(20)");

		await ExecutarScriptAsync("DDL/atualizacoes.sql");
	}

	/// <summary>
	/// Aparelho que ainda usa os servicos antigos passa para os do PegadaMV. A base do download e outra,
	/// entao a proxima sincronizacao pede tudo de novo; nada e apagado, para nao perder carrinho nem
	/// cliente ainda nao transmitido.
	/// </summary>
	private Task MigrarServidoresAsync() => _conexao.RunInTransactionAsync(conexao =>
	{
		bool Trocar(string codParametro, string antiga, string atual) => conexao.Execute(
			"UPDATE AFV_PARAMETRO_SINCRONIZACAO SET Valor = ? WHERE CodParametro = ? AND LOWER(Valor) = LOWER(?);",
			atual, codParametro, antiga) > 0;

		Trocar("UPLOADURL", UploadUrlAntiga, UploadUrlAtual);
		if (!Trocar("DOWNLOADURL", DownloadUrlAntiga, DownloadUrlAtual))
			return;

		conexao.Execute("UPDATE AFV_PARAMETRO_SINCRONIZACAO SET Valor = '2000-01-01T00:00:00' WHERE CodParametro = 'DATAULTIMAATUALIZACAO';");
		conexao.Execute("DELETE FROM TBT_SINCRONIZACAO_USUARIO;");
	});

	private async Task GarantirColunaAsync(string tabela, string coluna, string tipo)
	{
		var existe = await _conexao.ExecuteScalarAsync<int>(
			"SELECT COUNT(*) FROM pragma_table_info(?) WHERE UPPER(name) = UPPER(?);", tabela, coluna) > 0;
		if (!existe)
			await _conexao.ExecuteAsync($"ALTER TABLE {tabela} ADD COLUMN {coluna} {tipo};");
	}

	private async Task ExecutarScriptAsync(string caminhoEmResourcesRaw)
	{
		using var stream = await FileSystem.OpenAppPackageFileAsync(caminhoEmResourcesRaw);
		using var leitor = new StreamReader(stream);
		var script = await leitor.ReadToEndAsync();

		foreach (var statement in script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			// Um "statement" que sobra so com comentario (ex: nota explicativa no final do
			// arquivo, sem SQL depois e sem ';' fechando) nao tem nenhum comando de verdade -
			// sqlite3_prepare_v2 aceita esse texto mas devolve um statement NULO, e o binding
			// do SQLite no iOS nao lida bem com isso (silenciosamente falha com "not an error").
			// Descartar aqui em vez de tentar executar.
			var temComandoReal = statement
				.Split('\n')
				.Any(linha => !linha.TrimStart().StartsWith("--") && !string.IsNullOrWhiteSpace(linha));

			if (!temComandoReal)
				continue;

			await _conexao.ExecuteAsync(statement);
		}
	}
}
