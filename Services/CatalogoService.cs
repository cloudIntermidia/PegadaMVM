using Microsoft.Maui.Controls;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>
/// Consultas de produtos do Catalogo: a grade de modelos (PRO_MODELO_GET do PegadaMV), as cores de um
/// modelo e as fotos. O filtro segue ModeloRepository.MontarWhereNiveis, que por sua vez veio do
/// Modelo.m do PegadaIOS.
/// </summary>
public class CatalogoService
{
	private const string NivelTipoCatalogo = "9";
	private const string TipoProntaEntrega = "2";
	private const string TipoIndisponivel = "3";

	/// <summary>Altura das miniaturas dos cards, em pixels (170 pontos numa tela 2x com folga para o iPad de 13").</summary>
	public const int AlturaMiniatura = 420;

	/// <summary>Cards das Combinacoes: 3 por linha, bem maiores que os da grade de modelos.</summary>
	public const int AlturaMiniaturaGrande = 900;

	private const int MaximoMiniaturas = 200;

	private const string ComPrecoNasTabelas = """
		CodProduto IN (SELECT ITPF.CodProduto FROM TBT_ITEM_TABELA_PRECO ITPF
		               WHERE ITPF.Preco > 0
		                 AND ITPF.CodTabelaPreco IN (SELECT @CodTabelaPreco
		                                             UNION ALL
		                                             SELECT PTPC.CodTabelaPreco FROM TBT_PESSOA_TABELA_PRECO PTPC
		                                             WHERE @CodTabelaPreco = '-1' AND PTPC.CodPessoa = @CodPessoa))
		""";

	/// <summary>Cor, caixas em estoque e os tamanhos da grade do modelo ("37|38|39").</summary>
	private const string ColunasPlanilha = """
		, P.Custom3 AS DescricaoCor,
		VEP.QtdCaixa AS QtdCaixa,
		(SELECT GROUP_CONCAT(Descricao, '|')
		   FROM (SELECT DISTINCT D.Descricao
		           FROM TBT_DERIVACAO_GRADE DG
		           INNER JOIN TBT_DERIVACAO D ON D.CodDerivacao = DG.CodDerivacao
		          WHERE DG.CodGrade = M.CodGrade AND DG.IndAtivo = 1
		          ORDER BY CAST(D.Descricao AS DECIMAL))) AS Agrupador
		""";

	private readonly DatabaseService _databaseService;
	private readonly SessaoService _sessaoService;
	private readonly CacheRecente<ImageSource> _miniaturas = new(MaximoMiniaturas);

	public CatalogoService(DatabaseService databaseService, SessaoService sessaoService)
	{
		_databaseService = databaseService;
		_sessaoService = sessaoService;
	}

	/// <summary>Uma linha por modelo, com preco e estoques ja resolvidos (ver CAT_MODELOS_GET.sql).</summary>
	public async Task<List<ModeloCatalogo>> BuscarModelosAsync(ConsultaCatalogo consulta)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var parametros = ParametrosComuns(consulta);
		var filtros = MontarFiltros(consulta, parametros) + MontarMaisFiltros(consulta, parametros);

		var (sql, valores) = ManagerQuery.MakeSql("CAT_MODELOS_GET", "Query", parametros, new Dictionary<string, string> { ["Filtros"] = filtros });
		var modelos = await conexao.QueryAsync<ModeloCatalogo>(sql, valores);

		foreach (var modelo in modelos)
		{
			modelo.Descricao = modelo.Descricao?.Trim() ?? string.Empty;

			// Somente estoque: o caminhao azul fica no lugar do de pronta entrega.
			if (modelo.IsSoPE)
				modelo.ExibeProntaEntrega = false;
		}

		return modelos;
	}

	public async Task<bool> ConsultaExigeAtendimentoAsync(string? codMarca)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CAT_CONSULTA_SO_COM_ATENDIMENTO_GET", "Query", new { CodMarca = codMarca });
		return await conexao.ExecuteScalarAsync<int>(sql, parametros) == 1;
	}

	/// <summary>Parametro PRECOATENDIMENTO = "S": o preco so pode ser exibido com atendimento aberto.</summary>
	public async Task<bool> PrecoExigeAtendimentoAsync()
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CAT_PRECO_SO_COM_ATENDIMENTO_GET", "Query");
		return await conexao.ExecuteScalarAsync<string>(sql, parametros) == "S";
	}

	/// <summary>
	/// Foto de um card, reduzida e lida so quando ele aparece. Um CodProdutoFoto pode ter mais de uma
	/// linha; vale a de maior ID. Null quando a foto ainda nao foi sincronizada.
	/// </summary>
	public async Task<ImageSource?> ObterImagemAsync(string codProdutoFoto, int maiorLado = AlturaMiniatura)
	{
		if (string.IsNullOrEmpty(codProdutoFoto))
			return null;

		var chave = $"{codProdutoFoto}|{maiorLado}";
		if (_miniaturas.TryObter(chave, out var emCache))
			return emCache;

		if (await LerFotoAsync(codProdutoFoto, maiorLado) is not { } miniatura)
			return null;

		var imagem = ImageSource.FromStream(() => new MemoryStream(miniatura));
		_miniaturas.Guardar(chave, imagem);
		return imagem;
	}

	/// <summary>Bytes da foto reduzida, sem passar pelo cache dos cards.</summary>
	public async Task<byte[]?> LerFotoAsync(string codProdutoFoto, int maiorLado)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CAT_FOTO_PRODUTO_GET", "Query", new { CodProdutoFoto = codProdutoFoto });
		var bytes = await conexao.ExecuteScalarAsync<byte[]>(sql, parametros);
		return bytes is { Length: > 0 } ? await Task.Run(() => MiniaturaFoto.Reduzir(bytes, maiorLado)) : null;
	}

	/// <summary>
	/// Cores de um modelo, para a tela de Combinacoes, com os filtros da consulta que trouxe o modelo. So o
	/// texto pesquisado nao entra: achado o modelo, aparecem todas as cores dele. A cor do card vem primeiro.
	/// </summary>
	public async Task<List<ModeloCatalogo>> BuscarProdutosPorModeloAsync(string codModelo, string codProdutoAtual, ConsultaCatalogo consulta)
	{
		var parametros = ParametrosComuns(consulta);
		parametros["CodModelo"] = codModelo;
		parametros["CodProdutoAtual"] = codProdutoAtual;

		return await ConsultarCoresAsync<ModeloCatalogo>(consulta, parametros, "WHERE CodModelo = @CodModelo", "P.CodModelo = @CodModelo");
	}

	/// <summary>Todas as cores da consulta, na ordem dos modelos da tela, para o PDF. Aqui o texto pesquisado vale.</summary>
	public Task<List<ModeloCatalogo>> BuscarProdutosAsync(ConsultaCatalogo consulta) => BuscarProdutosAsync<ModeloCatalogo>(consulta);

	/// <summary>As mesmas cores com o que so a planilha leva. Os tamanhos pesam: conte antes com BuscarProdutosAsync.</summary>
	public Task<List<ProdutoPlanilha>> BuscarProdutosPlanilhaAsync(ConsultaCatalogo consulta) =>
		BuscarProdutosAsync<ProdutoPlanilha>(consulta, ColunasPlanilha);

	private Task<List<T>> BuscarProdutosAsync<T>(ConsultaCatalogo consulta, string extras = "") where T : ModeloCatalogo, new()
	{
		var parametros = ParametrosComuns(consulta);
		parametros["CodProdutoAtual"] = string.Empty;

		// Descarta logo no inicio o que nao pode entrar: sem isso os estoques seriam somados para o cadastro inteiro.
		var condicoes = new List<string>();
		if (consulta.SomenteComPreco)
			condicoes.Add(ComPrecoNasTabelas);
		if (!string.IsNullOrWhiteSpace(consulta.Pesquisa))
		{
			parametros["Pesquisa"] = $"%{consulta.Pesquisa}%";
			condicoes.Add("(DescricaoCompleta LIKE @Pesquisa OR CodModelo LIKE @Pesquisa)");
		}

		return ConsultarCoresAsync<T>(consulta, parametros,
			condicoes.Count > 0 ? "WHERE " + string.Join(" AND ", condicoes) : string.Empty,
			"P.CodProduto IN (SELECT CodProduto FROM CORES)",
			extras);
	}

	private async Task<List<T>> ConsultarCoresAsync<T>(ConsultaCatalogo consulta, Dictionary<string, object?> parametros, string filtroCores,
		string escopo, string extras = "") where T : ModeloCatalogo, new()
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var fragmentos = new Dictionary<string, string>
		{
			["FiltroCores"] = filtroCores,
			["Escopo"] = escopo,
			["Extras"] = extras,
			["Filtros"] = MontarFiltros(consulta, parametros)
				+ (consulta.SomenteComPreco ? " AND PRECO.Preco > 0" : string.Empty)
				+ MontarChecks(consulta, "SoPE.CodProduto"),
		};

		var (sql, valores) = ManagerQuery.MakeSql("CAT_PRODUTOS_POR_MODELO_GET", "Query", parametros, fragmentos);
		var produtos = await conexao.QueryAsync<T>(sql, valores);

		// Somente estoque: o caminhao azul fica no lugar do de pronta entrega.
		foreach (var produto in produtos.Where(p => p.IsSoPE))
			produto.ExibeProntaEntrega = false;

		return produtos;
	}

	/// <summary>Diferenciais (caracteristicas) do modelo no idioma do app ou, sem nenhum nele, o mais recente.</summary>
	public async Task<List<Diferencial>> BuscarDiferenciaisAsync(string codModelo, string idioma)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql("CAT_CARACTERISTICAS_MODELO_GET", "Query", new { CodModelo = codModelo, CodIdioma = idioma });
		var diferenciais = await conexao.QueryAsync<Diferencial>(sql, valores);

		if (diferenciais.Count == 0)
		{
			(sql, valores) = ManagerQuery.MakeSql("CAT_CARACTERISTICA_RECENTE_GET", "Query", new { CodModelo = codModelo });
			diferenciais = await conexao.QueryAsync<Diferencial>(sql, valores);
		}

		await Task.Run(() => diferenciais.ForEach(d => d.PrepararMiniatura()));
		return diferenciais;
	}

	/// <summary>Fotos do Detalhe do Produto: a principal primeiro, depois as extras.</summary>
	public async Task<List<FotoDetalhe>> ObterFotosDetalheAsync(string? codProdutoFoto)
	{
		if (string.IsNullOrEmpty(codProdutoFoto))
			return [];

		var conexao = await _databaseService.ObterConexaoAsync();
		var filtro = new { CodProdutoFoto = codProdutoFoto };

		var (sql, parametros) = ManagerQuery.MakeSql("CAT_FOTO_PRODUTO_GET", "Query", filtro);
		var fotos = await conexao.QueryScalarsAsync<byte[]>(sql, parametros);

		(sql, parametros) = ManagerQuery.MakeSql("CAT_FOTOS_EXTRAS_GET", "Query", filtro);
		fotos.AddRange(await conexao.QueryScalarsAsync<byte[]>(sql, parametros));

		return await Task.Run(() => fotos.Where(f => f is { Length: > 0 }).Select(f => new FotoDetalhe(f)).ToList());
	}

	private Dictionary<string, object?> ParametrosComuns(ConsultaCatalogo consulta)
	{
		var usuario = _sessaoService.UsuarioLogado;

		// Preposto: com atendimento valem as tabelas dele; sem, as do representante.
		var codPessoa = usuario?.CodTipoPessoa == "3" && consulta.CodAtendimento is null
			? usuario.CodRepresentantePreposto
			: usuario?.CodPessoa;

		return new Dictionary<string, object?>
		{
			["CodTabelaPreco"] = string.IsNullOrEmpty(consulta.CodTabelaPreco) ? ConsultaCatalogo.SemTabela : consulta.CodTabelaPreco,
			["CodPessoaCliente"] = consulta.CodPessoaCliente ?? "-1",
			["CodPessoa"] = codPessoa ?? "-1",
			["CodigoPessoaCD"] = usuario?.CodPessoaCD ?? "-1",
			["CodAtendimento"] = consulta.CodAtendimento ?? "-1",
		};
	}

	/// <summary>Niveis (opcoes do mesmo nivel = OU, niveis diferentes = E) e Tipo Catalogo.</summary>
	private static string MontarFiltros(ConsultaCatalogo consulta, Dictionary<string, object?> parametros)
	{
		var sql = string.Empty;

		var selects = consulta.Filtros
			.Where(f => f.CodNivel != NivelTipoCatalogo)
			.GroupBy(f => f.CodNivel)
			.Select(nivel => $"SELECT CodProduto FROM TBT_NIVEL_PRODUTO WHERE IndAtivo = 1 AND {FiltroNivelSql.Condicao(nivel.Key, nivel.Select(f => f.CodAtributo), parametros)}")
			.ToList();
		if (selects.Count > 0)
			sql += $" AND NP.CodProduto IN ({string.Join(" INTERSECT ", selects)})";

		return sql + MontarFiltroTipoCatalogo(consulta, parametros);
	}

	/// <summary>
	/// Tipo Catalogo nao e um nivel gravado no produto: olha a habilitacao de venda na tabela de preco.
	/// Sem exigir preco, basta o produto ter algum tipo de catalogo; sem cliente, vale tambem o tipo
	/// cadastrado nele.
	/// </summary>
	private static string MontarFiltroTipoCatalogo(ConsultaCatalogo consulta, Dictionary<string, object?> parametros)
	{
		var tipo = consulta.Filtros.FirstOrDefault(f => f.CodNivel == NivelTipoCatalogo)?.CodAtributo;
		if (tipo is null or "0")
			return string.Empty;

		var habilitacao = string.Empty;
		if (consulta.SomenteComPreco)
		{
			var coluna = consulta.EstoqueCaixa || tipo == TipoProntaEntrega
				? "ITP.HabilitaVendaPE = '1'"
				: $"ITP.HabilitaVenda = '{(tipo == TipoIndisponivel ? "0" : "1")}'";

			habilitacao = "EXISTS (SELECT 1 FROM TBT_ITEM_TABELA_PRECO ITP"
				+ $" WHERE ITP.CodProduto = P.CodProduto AND ITP.CodTabelaPreco = PRECO.CodTabelaPreco AND {coluna})";

			if (consulta.CodPessoaCliente is null)
			{
				parametros["TipoCatalogo"] = tipo;
				habilitacao = $"(PN1.CodNivel1 = @TipoCatalogo OR {habilitacao})";
			}

			habilitacao = " AND " + habilitacao;
		}

		return $" AND EXISTS (SELECT 1 FROM TBT_PRODUTO_NIVEL1 PN1 WHERE PN1.CodProduto = P.CodProduto{habilitacao})"
			+ (tipo == TipoProntaEntrega ? " AND P.IndProntaEntrega = 1" : string.Empty);
	}

	/// <summary>Pesquisa, "possui preco" e os checks do painel de filtros.</summary>
	private static string MontarMaisFiltros(ConsultaCatalogo consulta, Dictionary<string, object?> parametros)
	{
		var condicoes = new List<string>();

		if (consulta.SomenteComPreco)
			condicoes.Add("CASE WHEN @CodTabelaPreco = '-1' THEN IFNULL(PRECO_CLIENTE.Preco, PRECO.Preco) ELSE PRECO.Preco END > 0");

		// Redundante com a condicao acima, mas descarta logo no inicio o produto que nao esta na tabela.
		if (consulta.SomenteComPreco && !Equals(parametros["CodTabelaPreco"], ConsultaCatalogo.SemTabela))
			condicoes.Add("P.CodProduto IN (SELECT ITPF.CodProduto FROM TBT_ITEM_TABELA_PRECO ITPF"
				+ " WHERE ITPF.CodTabelaPreco = @CodTabelaPreco AND ITPF.Preco > 0)");

		if (!string.IsNullOrWhiteSpace(consulta.Pesquisa))
		{
			parametros["Pesquisa"] = $"%{consulta.Pesquisa}%";
			condicoes.Add("(P.DescricaoCompleta LIKE @Pesquisa OR P.CodModelo LIKE @Pesquisa)");
		}

		return Juntar(condicoes) + MontarChecks(consulta, "SoPE.CodModelo");
	}

	/// <summary>Favoritos e os checks do painel; "somente estoque" e do modelo na grade e da cor nas Combinacoes.</summary>
	private static string MontarChecks(ConsultaCatalogo consulta, string colunaSomenteEstoque)
	{
		var condicoes = new List<string>();

		if (consulta.Favoritos)
			condicoes.Add("IA.CodProduto = P.CodProduto");
		if (consulta.CampeaoVenda)
			condicoes.Add("P.IndCampeaoVenda = 1");
		if (consulta.Novidade)
			condicoes.Add("P.IndNovidade = 1");
		if (consulta.Midia)
			condicoes.Add("P.IndMidia = 1");
		if (consulta.Promocional)
			condicoes.Add(consulta.CodPessoaCliente is null ? "Promo.Preco > 0" : "PRECO.IndPromocional = 1");
		if (consulta.SomenteVendaEstoque)
			condicoes.Add($"{colunaSomenteEstoque} IS NOT NULL");

		// Marcados juntos, estes se somam.
		AdicionarAlternativas(condicoes,
			(consulta.MidiaAuxiliar, "IFNULL(P.IndMidiaAux, 0) = 1"),
			(consulta.Recomendacao, "IFNULL(P.IndRecomendacao, 0) = 1"));
		AdicionarAlternativas(condicoes,
			(consulta.EstoqueAvulso, "VEPA.IndEstoqueAvulso > 0"),
			(consulta.EstoqueFuturo, "VEPFU.IndEstoqueFuturo > 0"),
			(consulta.EstoqueCaixa, "VEP.IndEstoqueDisponivel > 0"));

		return Juntar(condicoes);
	}

	private static string Juntar(IEnumerable<string> condicoes) => string.Concat(condicoes.Select(c => $" AND {c}"));

	private static void AdicionarAlternativas(List<string> condicoes, params (bool Marcado, string Condicao)[] alternativas)
	{
		var marcadas = alternativas.Where(a => a.Marcado).Select(a => a.Condicao).ToList();
		if (marcadas.Count > 0)
			condicoes.Add($"({string.Join(" OR ", marcadas)})");
	}
}
