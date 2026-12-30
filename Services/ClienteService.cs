using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>
/// Clientes, grupos e listas de apoio (UF/Cidade/Situacao/Classe de Risco/Status/Preposto) do Novo
/// Atendimento - porte do ClienteRepository e do PessoaRepository do PegadaMV.
/// </summary>
public class ClienteService
{
	private const string ChaveUploadUrl = "UPLOADURL";
	private const string TipoGerente = "1";

	// Cadastro novo (codigo do app, com ponto) e o mesmo cliente devolvido pelo ERP nao aparecem juntos: na
	// carteira fica o do ERP; na lista completa, o do app.
	private static readonly Dictionary<string, string> SomenteCarteira = new()
	{
		["SufixoEndereco"] = string.Empty,
		["Visibilidade"] = """
			AND EXISTS (SELECT 1 FROM TBT_MARCA_CLIENTE MC WHERE MC.CodPessoaCliente = C.CodPessoaCliente
			            AND (MC.CodPessoaRepresentante = @CodPessoa OR MC.CodPessoaVendedor = @CodPessoa))
			AND NOT (C.CodPessoaCliente LIKE '%.%' AND EXISTS (SELECT 1 FROM TBT_PESSOA PA WHERE PA.CodPessoaAFV = C.CodPessoaCliente))
			""",
		["Limite"] = string.Empty,
	};

	private static readonly Dictionary<string, string> TodosClientes = new()
	{
		["SufixoEndereco"] = " || ', ' || EC.Cidade || ' - ' || EC.UF",
		["Visibilidade"] = "AND NOT EXISTS (SELECT 1 FROM TBT_CLIENTE CC WHERE CC.CodPessoaCliente = P.CodPessoaERP AND CC.CodPessoaCliente LIKE '%.%')",
		["Limite"] = "LIMIT 2000",
	};

	private readonly DatabaseService _databaseService;
	private readonly ParametroSincronizacaoStore _parametros;
	private readonly SyncApiClient _syncApiClient;

	public ClienteService(DatabaseService databaseService, ParametroSincronizacaoStore parametros, SyncApiClient syncApiClient)
	{
		_databaseService = databaseService;
		_parametros = parametros;
		_syncApiClient = syncApiClient;
	}

	private static string Todos => Traducao.Instancia["PedidoTela_Global_Todos"];

	private static OpcaoFiltro OpcaoTodos => new() { Codigo = "-1", Descricao = Todos };

	/// <summary>
	/// Clientes da carteira do usuario; o gerente, ou qualquer um com a feira liberada
	/// (LIBERACLIENTEFEIRA), ve todos. A pesquisa por texto e feita na tela, sobre esta lista.
	/// </summary>
	public async Task<List<Cliente>> BuscarClientesAsync(Usuario usuario, string? uf, string? cidade, string? situacao, string? classeRisco, string? status,
		string? codGrupoCliente = null, DateTime? cadastroInicial = null, DateTime? cadastroFinal = null)
	{
		var conexao = await _databaseService.ObterConexaoAsync();

		var (sqlFeira, _) = ManagerQuery.MakeSql("CLI_LIBERA_TODOS_GET", "Query");
		var veTodos = usuario.CodTipoPessoa == TipoGerente || await conexao.ExecuteScalarAsync<string>(sqlFeira) == "TRUE";

		var (sql, parametros) = ManagerQuery.MakeSql("CLI_CLIENTES_GET", "Query", new
		{
			usuario.CodPessoa,
			Uf = uf ?? "-1",
			Cidade = cidade ?? "-1",
			Situacao = situacao ?? "-1",
			ClasseRisco = classeRisco ?? "-1",
			Status = status ?? "-1",
			CodGrupoCliente = codGrupoCliente ?? "-1",
			CadastroInicial = cadastroInicial?.ToString("yyyy-MM-ddT00:00:00"),
			CadastroFinal = cadastroFinal?.ToString("yyyy-MM-ddT00:00:00"),
		}, veTodos ? TodosClientes : SomenteCarteira);

		return await conexao.QueryAsync<Cliente>(sql, parametros);
	}

	public async Task<List<GrupoCliente>> BuscarGruposAsync(Usuario usuario)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CLI_GRUPOS_GET", "Query", new { usuario.CodTipoPessoa, usuario.CodPessoa });
		return await conexao.QueryAsync<GrupoCliente>(sql, parametros);
	}

	public async Task<List<Cliente>> BuscarClientesDoGrupoAsync(string codGrupoCliente, Usuario usuario)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CLI_CLIENTES_GRUPO_GET", "Query", new { CodGrupoCliente = codGrupoCliente, usuario.CodTipoPessoa, usuario.CodPessoa });
		return await conexao.QueryAsync<Cliente>(sql, parametros);
	}

	public async Task<InfoCliente?> BuscarInfoAsync(string codPessoaCliente)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CLI_INFO_GET", "Query", new { CodPessoaCliente = codPessoaCliente });
		return (await conexao.QueryAsync<InfoCliente>(sql, parametros)).FirstOrDefault();
	}

	/// <summary>
	/// Pergunta ao servidor a situacao comercial atual dos clientes e grava o retorno (UpdateCliente do
	/// PegadaMV). Devolve false se o servidor recusar.
	/// </summary>
	public async Task<bool> AtualizarSituacaoComercialAsync(IReadOnlyList<string> codigos)
	{
		var baseUrl = await _parametros.ObterValorAsync(ChaveUploadUrl);
		if (string.IsNullOrWhiteSpace(baseUrl) || await _syncApiClient.AtualizarSituacaoClientesAsync(baseUrl, codigos) is not { } linhas)
			return false;

		var comandos = linhas
			.Where(l => !string.IsNullOrEmpty(l.GetValueOrDefault("CODPESSOACLIENTE")))
			.Select(l => ManagerQuery.MakeSql("CLI_SITUACAO_COMERCIAL_UPDATE", "Command", new
			{
				CodPessoaCliente = l["CODPESSOACLIENTE"],
				CodSituacaoCliente = l.GetValueOrDefault("CODSITUACAOCLIENTE"),
				CreditoLiberado = l.GetValueOrDefault("CREDITOLIBERADO"),
				IndAtivo = l.GetValueOrDefault("INDATIVO"),
				CodClasseRisco = l.GetValueOrDefault("CODCLASSERISCO"),
				UsaClasseRisco = l.GetValueOrDefault("USACLASSERISCO"),
				UltimaAtualizacao = l.GetValueOrDefault("ULTIMAATUALIZACAO"),
			}))
			.ToList();

		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.RunInTransactionAsync(c =>
		{
			foreach (var (sql, parametros) in comandos)
				c.Execute(sql, parametros);
		});
		return true;
	}

	/// <summary>Lista fixa de UFs (igual a referencia - NovoAtendimentoViewModel.ObterUFs, nao vem de tabela).</summary>
	public List<OpcaoFiltro> ObterUFs() => new()
	{
		OpcaoTodos,
		new() { Codigo = "AC", Descricao = "AC" }, new() { Codigo = "AL", Descricao = "AL" },
		new() { Codigo = "AM", Descricao = "AM" }, new() { Codigo = "AP", Descricao = "AP" },
		new() { Codigo = "BA", Descricao = "BA" }, new() { Codigo = "CE", Descricao = "CE" },
		new() { Codigo = "DF", Descricao = "DF" }, new() { Codigo = "ES", Descricao = "ES" },
		new() { Codigo = "GO", Descricao = "GO" }, new() { Codigo = "MA", Descricao = "MA" },
		new() { Codigo = "MG", Descricao = "MG" }, new() { Codigo = "MS", Descricao = "MS" },
		new() { Codigo = "MT", Descricao = "MT" }, new() { Codigo = "PA", Descricao = "PA" },
		new() { Codigo = "PB", Descricao = "PB" }, new() { Codigo = "PE", Descricao = "PE" },
		new() { Codigo = "PI", Descricao = "PI" }, new() { Codigo = "PR", Descricao = "PR" },
		new() { Codigo = "RJ", Descricao = "RJ" }, new() { Codigo = "RN", Descricao = "RN" },
		new() { Codigo = "RO", Descricao = "RO" }, new() { Codigo = "RR", Descricao = "RR" },
		new() { Codigo = "RS", Descricao = "RS" }, new() { Codigo = "SC", Descricao = "SC" },
		new() { Codigo = "SE", Descricao = "SE" }, new() { Codigo = "SP", Descricao = "SP" },
		new() { Codigo = "TO", Descricao = "TO" },
	};

	/// <summary>Lista fixa de status (igual a referencia - NovoAtendimentoViewModel.ObterStatus). Compara com IndAtivo do cliente, nao vem de tabela.</summary>
	public List<OpcaoFiltro> ObterStatus() => new()
	{
		OpcaoTodos,
		new() { Codigo = "Ativo", Descricao = Traducao.Instancia["SelecaoClienteStatusAtivo"] },
		new() { Codigo = "Inativo", Descricao = Traducao.Instancia["SelecaoClienteStatusInativo"] },
	};

	public async Task<List<OpcaoFiltro>> BuscarCidadesPorUFAsync(string uf)
	{
		var conexao = await _databaseService.ObterConexaoAsync();

		var (sql, parametros) = ManagerQuery.MakeSql("CLI_CIDADES_POR_UF_GET", "Query", new { Uf = uf });
		var cidades = await conexao.QueryAsync<OpcaoFiltro>(sql, parametros);
		cidades.Insert(0, OpcaoTodos);
		return cidades;
	}

	public async Task<List<OpcaoFiltro>> BuscarSituacoesAsync()
	{
		var conexao = await _databaseService.ObterConexaoAsync();

		var (sql, parametros) = ManagerQuery.MakeSql("CLI_SITUACOES_GET", "Query");
		var situacoes = await conexao.QueryAsync<OpcaoFiltro>(sql, parametros);
		situacoes.Insert(0, OpcaoTodos);
		return situacoes;
	}

	public async Task<List<OpcaoFiltro>> BuscarClassesRiscoAsync()
	{
		var conexao = await _databaseService.ObterConexaoAsync();

		var (sql, parametros) = ManagerQuery.MakeSql("CLI_CLASSES_RISCO_GET", "Query");
		var classes = await conexao.QueryAsync<OpcaoFiltro>(sql, parametros);
		classes.Insert(0, OpcaoTodos);
		return classes;
	}

	/// <summary>
	/// Prepostos do vendedor logado - porta fiel de PessoaRepository.BuscarPrepostos/
	/// BuscarPrepostosPorRep. CodTipoPessoa "3" busca o proprio vendedor (via TBT_MARCA_CLIENTE
	/// como CodPessoaVendedor); qualquer outro tipo busca os prepostos abaixo dele como
	/// representante. Retorna lista vazia (sem Preposto pra escolher) se nao achar nenhum -
	/// NovoAtendimentoViewModel usa isso pra decidir se mostra o seletor.
	/// </summary>
	public async Task<List<OpcaoFiltro>> BuscarPrepostosAsync(string codPessoaVendedor, string codTipoPessoa)
	{
		var conexao = await _databaseService.ObterConexaoAsync();

		string nomeArquivo = codTipoPessoa == "3" ? "CLI_PREPOSTOS_VENDEDOR_GET" : "CLI_PREPOSTOS_REPRESENTANTE_GET";
		var (sql, parametros) = ManagerQuery.MakeSql(nomeArquivo, "Query", new { CodPessoaVendedor = codPessoaVendedor });
		return await conexao.QueryAsync<OpcaoFiltro>(sql, parametros);
	}
}
