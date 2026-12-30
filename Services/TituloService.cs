using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>Consultas de Negocio > Titulos (TituloRepository do PegadaMV).</summary>
public class TituloService(DatabaseService databaseService)
{
	private const string Gerente = "1";

	/// <summary>Titulos dos clientes do representante ou vendedor.</summary>
	private const string ClientesDoVendedor = """
		AND C.CodPessoaCliente IN (SELECT MC.CodPessoaCliente FROM TBT_MARCA_CLIENTE MC
		                            WHERE MC.CodPessoaRepresentante = @CodPessoa OR MC.CodPessoaVendedor = @CodPessoa)
		""";

	private const string ClientesDoGerente = """
		AND T.CodPessoaCliente IN (SELECT MC.CodPessoaCliente FROM TBT_GERENTE_VENDEDOR GV
		                                  INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaRepresentante = GV.CodPessoaRepresentante
		                            WHERE GV.CodPessoaGerente = @CodPessoa)
		""";

	/// <summary>Nos usuarios, o representante do titulo tambem precisa ser o do cliente.</summary>
	private const string RepresentantesDoVendedor = """
		AND (T.CodPessoaCliente, T.CodPessoaRepresentante) IN
		    (SELECT MC.CodPessoaCliente, MC.CodPessoaRepresentante FROM TBT_MARCA_CLIENTE MC
		      WHERE MC.CodPessoaRepresentante = @CodPessoa OR MC.CodPessoaVendedor = @CodPessoa)
		""";

	private const string RepresentantesDoGerente = """
		AND (T.CodPessoaCliente, T.CodPessoaRepresentante) IN
		    (SELECT MC.CodPessoaCliente, MC.CodPessoaRepresentante FROM TBT_GERENTE_VENDEDOR GV
		            INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaRepresentante = GV.CodPessoaRepresentante
		      WHERE GV.CodPessoaGerente = @CodPessoa)
		""";

	private const string ComGrupo = "AND GC.CodGrupoCliente IS NOT NULL";

	private async Task<List<T>> ConsultarAsync<T>(string nome, Dictionary<string, object?>? valores = null, Dictionary<string, string>? fragmentos = null) where T : new()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores, fragmentos);
		return await conexao.QueryAsync<T>(sql, valoresSql);
	}

	/// <summary>O gerente ve todos os titulos do aparelho.</summary>
	public Task<List<Titulo>> BuscarTitulosAsync(ConsultaTitulos consulta, Usuario usuario)
	{
		var filtros = new FiltrosSql();
		filtros.Somar("T.CodSituacaoTitulo = @CodSituacao", "CodSituacao", consulta.CodSituacao);
		filtros.Somar("T.DataVencimento >= @VencimentoInicial", "VencimentoInicial", FiltrosSql.Data(consulta.VencimentoInicial));
		filtros.Somar("T.DataVencimento <= @VencimentoFinal", "VencimentoFinal", FiltrosSql.Data(consulta.VencimentoFinal));
		filtros.Somar("T.DataEmissao >= @EmissaoInicial", "EmissaoInicial", FiltrosSql.Data(consulta.EmissaoInicial));
		filtros.Somar("T.DataEmissao <= @EmissaoFinal", "EmissaoFinal", FiltrosSql.Data(consulta.EmissaoFinal));
		filtros.Somar("T.NumeroNF LIKE '%' || @NotaFiscal || '%'", "NotaFiscal", consulta.NotaFiscal);
		filtros.Somar("T.CodPessoaCliente = @CodPessoaCliente", "CodPessoaCliente", consulta.CodPessoaCliente);
		filtros.Somar("C.CodGrupoCliente = @CodGrupoCliente", "CodGrupoCliente", consulta.CodGrupoCliente);
		filtros.Somar("T.Tipo = @TipoDocumento", "TipoDocumento", consulta.TipoDocumento);
		filtros.Somar("T.CodPortador = @CodPortador", "CodPortador", consulta.CodPortador);
		filtros.Somar("T.NumeroTitulo LIKE '%' || @NumeroTitulo || '%'", "NumeroTitulo", consulta.NumeroTitulo);
		filtros.Valores["CodPessoa"] = usuario.CodPessoa;

		return ConsultarAsync<Titulo>("TIT_TITULOS_GET", filtros.Valores, new()
		{
			["Acesso"] = usuario.CodTipoPessoa == Gerente ? string.Empty : ClientesDoVendedor,
			["Filtros"] = filtros.Sql,
		});
	}

	// ------------------------------------------------------------------ Opcoes dos filtros

	public Task<List<OpcaoFiltro>> BuscarSituacoesAsync() => ConsultarAsync<OpcaoFiltro>("TIT_SITUACOES_GET");

	public Task<List<OpcaoFiltro>> BuscarVendedoresAsync(ConsultaTitulos consulta, Usuario usuario) =>
		BuscarOpcoesAsync("T.CodPessoaRepresentante", "'(' || T.CodPessoaRepresentante || ') ' || REP.Nome", consulta, usuario, porRepresentante: true);

	/// <summary>O grupo ja escolhido nao restringe a propria lista.</summary>
	public Task<List<OpcaoFiltro>> BuscarGruposAsync(ConsultaTitulos consulta, Usuario usuario) =>
		BuscarOpcoesAsync("GC.CodGrupoCliente", "'(' || GC.CodGrupoCliente || ') ' || GC.Descricao", consulta with { CodGrupoCliente = null }, usuario);

	public Task<List<OpcaoFiltro>> BuscarTiposDocumentoAsync(ConsultaTitulos consulta, Usuario usuario) =>
		BuscarOpcoesAsync("T.Tipo", "T.Tipo", consulta, usuario);

	public Task<List<OpcaoFiltro>> BuscarPortadoresAsync(ConsultaTitulos consulta, Usuario usuario) =>
		BuscarOpcoesAsync("T.CodPortador", "T.CodPortador", consulta, usuario);

	private Task<List<OpcaoFiltro>> BuscarOpcoesAsync(string codigo, string descricao, ConsultaTitulos consulta, Usuario usuario, bool porRepresentante = false)
	{
		var filtros = new FiltrosSql();
		filtros.Somar("T.CodPessoaCliente = @CodPessoaCliente", "CodPessoaCliente", consulta.CodPessoaCliente);
		filtros.Somar("GC.CodGrupoCliente = @CodGrupoCliente", "CodGrupoCliente", consulta.CodGrupoCliente);
		filtros.Somar("T.NumeroTitulo = @NotaFiscal", "NotaFiscal", consulta.NotaFiscal);
		filtros.Somar("T.CodSituacaoTitulo = @CodSituacao", "CodSituacao", consulta.CodSituacao);
		filtros.Valores["CodPessoa"] = usuario.CodPessoa;

		var gerente = usuario.CodTipoPessoa == Gerente;
		return ConsultarAsync<OpcaoFiltro>("TIT_OPCOES_GET", filtros.Valores, new()
		{
			["Codigo"] = codigo,
			["Descricao"] = descricao,
			["Acesso"] = porRepresentante
				? gerente ? RepresentantesDoGerente : RepresentantesDoVendedor
				: $"{(gerente ? ClientesDoGerente : ClientesDoVendedor)}\n{ComGrupo}",
			["Filtros"] = filtros.Sql,
		});
	}
}
