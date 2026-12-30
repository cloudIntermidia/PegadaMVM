using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using PegadaMVM.Services.Pdf;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>Consultas e impressao de Negocio > Notas (NotaFiscalRepository do PegadaMV).</summary>
public class NotaFiscalService(DatabaseService databaseService, ParametroSincronizacaoStore parametros, ImagensRelatorioService imagensService)
{
	private const string Gerente = "1";

	private const string ClientesDoUsuario = """
		AND NF.CodPessoaCliente IN (SELECT MC.CodPessoaCliente FROM TBT_MARCA_CLIENTE MC
		                             WHERE MC.CodPessoaRepresentante = @CodPessoa OR MC.CodPessoaVendedor = @CodPessoa)
		AND C.CodPessoaCliente IS NOT NULL
		""";

	private async Task<List<T>> ConsultarAsync<T>(string nome, object? valores = null, Dictionary<string, string>? fragmentos = null) where T : new()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores, fragmentos);
		return await conexao.QueryAsync<T>(sql, valoresSql);
	}

	/// <summary>O gerente ve todas as notas do aparelho.</summary>
	public Task<List<NotaFiscal>> BuscarNotasAsync(ConsultaNotas consulta, Usuario usuario)
	{
		var filtros = new FiltrosSql();
		filtros.Somar("NF.CodSituacaoNotaFiscal = @CodSituacao", "CodSituacao", consulta.CodSituacao);
		filtros.Somar("NF.DataEmissao >= @EmissaoInicial", "EmissaoInicial", FiltrosSql.Data(consulta.EmissaoInicial));
		filtros.Somar("NF.DataEmissao <= @EmissaoFinal", "EmissaoFinal", FiltrosSql.Data(consulta.EmissaoFinal));
		filtros.Somar("NF.NumeroNF LIKE '%' || @NumeroNota || '%'", "NumeroNota", consulta.NumeroNota);
		filtros.Somar("""
			(NF.CodEmpresa, NF.NumeroNF, NF.SerieNF) IN
			    (SELECT IP.CodEmpresa, IP.NumeroNF, IP.SerieNF FROM TBT_ITEM_PEDIDO IP WHERE IP.CodPedido LIKE '%' || @NumeroPedido || '%')
			""", "NumeroPedido", consulta.NumeroPedido);
		filtros.Somar("NF.CodPessoaCliente = @CodPessoaCliente", "CodPessoaCliente", consulta.CodPessoaCliente);
		filtros.Somar("C.CodGrupoCliente = @CodGrupoCliente", "CodGrupoCliente", consulta.CodGrupoCliente);
		filtros.Somar("NF.CodPessoaCliente IN (SELECT MCV.CodPessoaCliente FROM TBT_MARCA_CLIENTE MCV WHERE MCV.CodPessoaVendedor = @CodPessoaVendedor)",
			"CodPessoaVendedor", consulta.CodPessoaVendedor);
		filtros.Valores["CodPessoa"] = usuario.CodPessoa;

		return ConsultarAsync<NotaFiscal>("NOT_NOTAS_GET", filtros.Valores, new()
		{
			["Acesso"] = usuario.CodTipoPessoa == Gerente ? string.Empty : ClientesDoUsuario,
			["Filtros"] = filtros.Sql,
		});
	}

	public Task<List<OpcaoFiltro>> BuscarVendedoresAsync(Usuario usuario) =>
		ConsultarAsync<OpcaoFiltro>("NOT_VENDEDORES_GET", new { usuario.CodPessoa, usuario.CodTipoPessoa });

	public Task<List<OpcaoFiltro>> BuscarSituacoesAsync() => ConsultarAsync<OpcaoFiltro>("NOT_SITUACOES_GET");

	/// <summary>Devolve o caminho do PDF gerado.</summary>
	/// <param name="filtrouCliente">A consulta foi de um cliente so: o nome dele sai no alto.</param>
	public async Task<string> GerarPdfAsync(IReadOnlyList<NotaFiscal> notas, bool filtrouCliente, Usuario usuario)
	{
		var dados = new ImpressaoNotas(notas, filtrouCliente, usuario.Nome,
			await parametros.ObterValorAsync("VERSAOSISTEMA_XAM") ?? string.Empty, await imagensService.BuscarLogoAsync());
		var nome = string.Join("_", usuario.Nome.Split(Path.GetInvalidFileNameChars()));
		var arquivo = Path.Combine(FileSystem.CacheDirectory, $"{nome}_{DateTime.Now:yyMMdd}.pdf");
		await Task.Run(() => RelatorioNotasPdf.Gerar(arquivo, dados));
		return arquivo;
	}
}
