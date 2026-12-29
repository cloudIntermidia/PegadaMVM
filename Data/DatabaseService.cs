using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using SQLite;

namespace PegadaMVM.Data;

/// <summary>
/// Conexao com o banco SQLite local. Comeca minima, so com a tabela de Usuario
/// (o que a tela de Login precisa). Cada modulo novo adiciona suas proprias tabelas aqui,
/// conforme a regra combinada de "telas primeiro, infra depois".
/// </summary>
public class DatabaseService
{
	private const string NomeArquivoBanco = "pegadamvm.db3";

	public static string CaminhoBanco => Path.Combine(FileSystem.AppDataDirectory, NomeArquivoBanco);

	private SQLiteAsyncConnection? _conexao;

	/// <summary>
	/// Exposto como publico para que outros modulos de infraestrutura (ex: o motor de
	/// Sincronizacao, em Services/Sync) possam criar/gravar suas proprias tabelas na mesma
	/// conexao, sem duplicar a logica de abrir/cachear o SQLiteAsyncConnection.
	/// </summary>
	public async Task<SQLiteAsyncConnection> ObterConexaoAsync()
	{
		if (_conexao is not null)
			return _conexao;

		var caminhoBanco = CaminhoBanco;
		System.Diagnostics.Debug.WriteLine("########################################");
		System.Diagnostics.Debug.WriteLine($"[PegadaMVM] Banco de dados em: {caminhoBanco}");
		System.Diagnostics.Debug.WriteLine("########################################");

		// storeDateTimeAsTicks: false - o motor de sincronizacao (Services/Sync) grava datas
		// como texto ISO-8601 (generico, sem conhecer o tipo de cada coluna de antemao), nao
		// como ticks. Com o padrao da biblioteca (true), qualquer coluna DATETIME lida atraves
		// de uma propriedade DateTime tipada (ex: SemanaProducao.DataInicial/DataFinal) voltava
		// silenciosamente como 0001-01-01 (SQLite tenta ler o texto como INTEGER de ticks e
		// coage pra 0) em vez de lancar erro - bug real encontrado testando o Detalhe do Produto
		// (Semana aparecia "01/01/0001 a 01/01/0001").
		_conexao = new SQLiteAsyncConnection(caminhoBanco, storeDateTimeAsTicks: false);

		// Sem isso o SQLite usa busy_timeout=0: quando o motor de sincronizacao promove varias
		// tabelas em paralelo (SyncOrchestrator.ConcorrenciaMaxima) na MESMA conexao, a segunda
		// transacao que tenta escrever enquanto a primeira ainda esta com o lock recebe
		// SQLITE_BUSY na hora em vez de esperar - foi exatamente isso que deixou
		// TBT_NIVEL_PRODUTO/TBT_NIVEL_ATRIBUTO com o dado preso na tabela de staging (a
		// promocao lancava excecao, virava so um aviso silencioso, nunca mostrado na tela).
		_conexao.GetConnection().BusyTimeout = TimeSpan.FromSeconds(10);

		// O SQLite do iOS vem com 512 KB de cache: a busca do Catalogo relia a mesma pagina do disco
		// varias vezes. 64 MB, como no PegadaMV.
		await _conexao.ExecuteScalarAsync<int>("PRAGMA cache_size = -65536;");

		// Schema real do PegadaMV (TBT_x/SYNC_x/AFV_PARAMETRO_SINCRONIZACAO) - ver
		// Data/DatabaseInitializer.cs e Resources/Raw/DDL/init.sql. So cria na primeira
		// abertura do banco.
		await new DatabaseInitializer(_conexao).InicializarAsync();

#if DEBUG
		// So em desenvolvimento: em producao seria um login valido para qualquer pessoa, e
		// voltaria a existir a cada "Limpar Dados" (que esvazia TBT_USUARIO).
		await SeedUsuarioTesteAsync(_conexao);
#endif

		return _conexao;
	}

	/// <summary>
	/// Cria um usuario (+ pessoa vinculada) de teste na primeira execucao, pra dar pra testar
	/// o Login de ponta a ponta antes de sincronizar de verdade contra o servidor.
	/// </summary>
	private static async Task SeedUsuarioTesteAsync(SQLiteAsyncConnection conexao)
	{
		var existeAlgumUsuario = await conexao.Table<Usuario>().CountAsync() > 0;
		if (existeAlgumUsuario)
			return;

		const string codPessoaTeste = "TESTE";

		var (sqlInsertPessoa, parametrosInsertPessoa) = ManagerQuery.MakeSql("USU_PESSOA_TESTE_INSERT", "Command", new
		{
			CodPessoa = codPessoaTeste,
			Nome = "Usuario de Teste",
		});
		await conexao.ExecuteAsync(sqlInsertPessoa, parametrosInsertPessoa);

		await conexao.InsertAsync(new Usuario
		{
			CodUsuario = 1,
			CodPessoa = codPessoaTeste,
			Login = "teste",
			Senha = "1234",
			IndAtivo = 1
		});
	}

	/// <summary>
	/// PRO_USUARIO_GET_POR_USUARIO do PegadaMV: usuario e pessoa ativos, login sem diferenciar
	/// maiusculas/minusculas. Nao confere a senha - isso e regra do UsuarioService.
	/// </summary>
	public async Task<Usuario?> BuscarUsuarioPorLoginAsync(string login)
	{
		var conexao = await ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("USU_USUARIO_POR_LOGIN_GET", "Query", new { Login = login });
		var usuario = (await conexao.QueryAsync<Usuario>(sql, parametros)).FirstOrDefault();

		if (usuario is not null)
			await PreencherDadosPessoaAsync(conexao, usuario);

		return usuario;
	}

	public async Task<Usuario?> BuscarUsuarioPorCodigoAsync(int codUsuario)
	{
		var conexao = await ObterConexaoAsync();
		var usuario = await conexao.Table<Usuario>()
			.Where(u => u.CodUsuario == codUsuario)
			.FirstOrDefaultAsync();

		if (usuario is not null)
			await PreencherDadosPessoaAsync(conexao, usuario);

		return usuario;
	}

	/// <summary>Nome e CodTipoPessoa nao vem de TBT_USUARIO - vem de TBT_PESSOA via CodPessoa.</summary>
	private static async Task PreencherDadosPessoaAsync(SQLiteAsyncConnection conexao, Usuario usuario)
	{
		var (sqlNome, parametrosNome) = ManagerQuery.MakeSql("USU_PESSOA_NOME_GET", "Query", new { usuario.CodPessoa });
		usuario.Nome = await conexao.ExecuteScalarAsync<string>(sqlNome, parametrosNome) ?? string.Empty;

		var (sqlTipo, parametrosTipo) = ManagerQuery.MakeSql("USU_PESSOA_TIPO_GET", "Query", new { usuario.CodPessoa });
		usuario.CodTipoPessoa = await conexao.ExecuteScalarAsync<string>(sqlTipo, parametrosTipo) ?? string.Empty;

		// TBT_USUARIO.CodMarca vem vazio na carga sincronizada (confirmado no banco local -
		// todo TBT_USUARIO tem essa coluna em branco). Sem isso, ClienteService.BuscarClientesAsync
		// nunca acha nenhum cliente: o filtro de visibilidade compara TBT_MARCA_CLIENTE.CodMarca
		// (sempre "1" nos dados reais) contra uma string vazia. Resolve pela propria associacao
		// do vendedor em TBT_MARCA_CLIENTE (mais correto que so pegar a primeira TBT_MARCA,
		// caso um dia existam varias marcas de verdade).
		if (string.IsNullOrWhiteSpace(usuario.CodMarca))
		{
			var (sqlMarca, parametrosMarca) = ManagerQuery.MakeSql("USU_MARCA_POR_PESSOA_GET", "Query", new { usuario.CodPessoa });
			usuario.CodMarca = await conexao.ExecuteScalarAsync<string>(sqlMarca, parametrosMarca);
		}

		var (sqlCd, parametrosCd) = ManagerQuery.MakeSql("USU_PESSOA_CD_GET", "Query", new { usuario.CodPessoa });
		usuario.IsPessoaCD = await conexao.ExecuteScalarAsync<int>(sqlCd, parametrosCd) > 0;

		if (usuario.CodTipoPessoa == "3")
		{
			var (sqlRepresentante, parametrosRepresentante) = ManagerQuery.MakeSql("PRO_REPRESENTANTE_POR_PESSOA_GET", "Query", new { CodPessoaVendedor = usuario.CodPessoa });
			usuario.CodRepresentantePreposto = await conexao.ExecuteScalarAsync<string>(sqlRepresentante, parametrosRepresentante);
		}
	}
}
