using System.Globalization;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>Consultas da Pronta Entrega: lista, totais do CD, grade por caixa ou por par e a separacao das caixas vendidas.</summary>
public class ProntaEntregaService
{
	private const string NivelCD = "7";
	private const string NivelTipoCatalogo = "9";
	private const string PaisBrasil = "1";
	private const string SemAtendimento = "1";

	/// <summary>Preco da tabela do atendimento, se ela estiver ativa e vigente.</summary>
	private const string PrecoDoAtendimento = """
		LEFT JOIN TBT_ITEM_TABELA_PRECO PRECO ON PRECO.CodProduto = P.CodProduto AND PRECO.CodTabelaPreco = (
			SELECT TP.CodTabelaPreco FROM TBT_TABELA_PRECO TP
			WHERE TP.CodTabelaPreco = @CodTabelaPreco AND TP.IndAtivo = 1 AND TP.InicioVigencia <= DATE('NOW') AND TP.FinalVigencia >= DATE('NOW'))
		""";

	/// <summary>Sem atendimento valem as tabelas do representante.</summary>
	private const string PrecoDoRepresentante = """
		LEFT JOIN (
			SELECT ITP.CodProduto, ITP.CodTabelaPreco, ITP.Preco, ITP.PrecoPVL, ITP.Desconto
			FROM TBT_ITEM_TABELA_PRECO ITP
			INNER JOIN TBT_TABELA_PRECO TP ON TP.CodTabelaPreco = ITP.CodTabelaPreco
			WHERE TP.IndAtivo = 1 AND TP.InicioVigencia <= DATE('NOW') AND TP.FinalVigencia >= DATE('NOW')
			  AND EXISTS (SELECT 1 FROM TBT_PESSOA_TABELA_PRECO PTP WHERE PTP.CodTabelaPreco = TP.CodTabelaPreco AND PTP.CodPessoa = @CodRepresentante)
			GROUP BY ITP.CodProduto
		) PRECO ON PRECO.CodProduto = P.CodProduto
		LEFT JOIN (
			SELECT ITP.CodProduto, MAX(ITP.Preco) AS Preco, ITP.PrecoOriginal
			FROM TBT_TABELA_PRECO T
			INNER JOIN TBT_ITEM_TABELA_PRECO ITP ON ITP.CodTabelaPreco = T.CodTabelaPreco AND ITP.IndPromocional = 1
			INNER JOIN TBT_PESSOA_TABELA_PRECO PTP ON PTP.CodTabelaPreco = T.CodTabelaPreco AND PTP.CodPessoa = @CodRepresentante
			WHERE T.InicioVigencia <= DATE('NOW') AND T.FinalVigencia >= DATE('NOW')
			GROUP BY ITP.CodProduto
		) PROMO ON PROMO.CodProduto = P.CodProduto
		""";

	/// <summary>Quem vende pelo iPad so ve, sem atendimento, o que a tabela libera para pronta entrega.</summary>
	private const string LiberadoParaVenda = """
		 AND (IFNULL((SELECT MAX(U.FazPedidoIpad) FROM TBT_USUARIO U WHERE U.CodPessoa = @CodPessoa), 0) <> 1
		      OR EXISTS (SELECT 1 FROM TBT_ITEM_TABELA_PRECO ITP
		                 WHERE ITP.CodProduto = P.CodProduto AND ITP.CodTabelaPreco = PRECO.CodTabelaPreco AND ITP.HabilitaVendaPE = '1'))
		""";

	private readonly DatabaseService _databaseService;
	private readonly SessaoService _sessaoService;

	public ProntaEntregaService(DatabaseService databaseService, SessaoService sessaoService)
	{
		_databaseService = databaseService;
		_sessaoService = sessaoService;
	}

	private string CodPessoaCD => _sessaoService.UsuarioLogado?.CodPessoaCD ?? string.Empty;

	// ------------------------------------------------------------------ Lista

	public Task<List<ModeloProntaEntrega>> BuscarAsync(ConsultaProntaEntrega consulta)
	{
		var usuario = _sessaoService.UsuarioLogado;
		var comAtendimento = consulta.CodAtendimento is not null;
		var parametros = new Dictionary<string, object?>
		{
			["CodPessoaCD"] = CodPessoaCD,
			["CodAtendimento"] = consulta.CodAtendimento ?? SemAtendimento,
			["CodTabelaPreco"] = consulta.CodTabelaPreco,
			["CodPessoa"] = usuario?.CodPessoa,
			["CodRepresentante"] = usuario?.CodTipoPessoa == "3" ? usuario.CodRepresentantePreposto : usuario?.CodPessoa,
		};

		var fragmentos = new Dictionary<string, string>
		{
			["Precos"] = comAtendimento ? PrecoDoAtendimento : PrecoDoRepresentante,
			["Promocao"] = comAtendimento ? "PRECO.IndPromocional" : "PROMO.Preco",
			["PrecoOriginal"] = comAtendimento ? "PRECO.PrecoOriginal" : "PROMO.PrecoOriginal",
			["Filtros"] = MontarFiltros(consulta, parametros) + (comAtendimento ? string.Empty : LiberadoParaVenda),
			["Ordem"] = consulta.Ordem switch
			{
				OrdemPE.ProdutoCrescente => "CAST(P.CodProduto AS INTEGER) ASC",
				OrdemPE.ProdutoDecrescente => "CAST(P.CodProduto AS INTEGER) DESC",
				OrdemPE.ParesCrescente => "SUM(VEP.Quantidade) ASC",
				OrdemPE.ParesDecrescente => "SUM(VEP.Quantidade) DESC",
				_ => "L.Descricao",
			},
		};

		return ConsultarAsync<ModeloProntaEntrega>("PE_LISTA_GET", parametros, fragmentos);
	}

	private static string MontarFiltros(ConsultaProntaEntrega consulta, Dictionary<string, object?> parametros)
	{
		var filtros = new List<string>();

		if (!string.IsNullOrWhiteSpace(consulta.Pesquisa))
		{
			parametros["Pesquisa"] = $"%{consulta.Pesquisa.Trim()}%";
			filtros.Add("(P.DescricaoCompleta LIKE @Pesquisa OR P.CodModelo LIKE @Pesquisa)");
		}

		var porNivel = consulta.Filtros.GroupBy(f => f.CodNivel).ToList();
		var niveis = porNivel
			.Where(n => n.Key is not (NivelCD or NivelTipoCatalogo))
			.Select(n => $"SELECT CodProduto FROM TBT_NIVEL_PRODUTO WHERE IndAtivo = 1 AND {FiltroNivelSql.Condicao(n.Key, n.Select(f => f.CodAtributo), parametros)}")
			.ToList();
		if (niveis.Count > 0)
			filtros.Add($"P.CodProduto IN ({string.Join(" INTERSECT ", niveis)})");

		// O CD e o deposito do estoque, nao um atributo do produto.
		if (porNivel.FirstOrDefault(n => n.Key == NivelCD) is { } cds)
			filtros.Add($"VEP.CodFabrica IN ({FiltroNivelSql.Lista(cds.Select(f => f.CodAtributo), parametros)})");

		var estoques = new List<string>();
		if (consulta.EstoqueAvulso)
			estoques.Add("VEP.IndEstoqueAvulso > 0");
		if (consulta.EstoqueFuturo)
			estoques.Add("VEP.IndEstoqueFuturo > 0");
		if (consulta.EstoqueCaixa)
			estoques.Add("(VEP.IndEstoqueDisponivel > 0 AND VEP.IndEstoqueAvulso = 0)");
		if (estoques.Count > 0)
			filtros.Add($"({string.Join(" OR ", estoques)})");

		if (consulta.Favoritos)
			filtros.Add("IA.CodProduto IS NOT NULL");
		if (consulta.Promocional)
			filtros.Add(consulta.CodAtendimento is null ? "PROMO.Preco > 0" : "PRECO.IndPromocional = 1");
		if (consulta.CampeaoVenda)
			filtros.Add("P.IndCampeaoVenda = 1");
		if (consulta.Novidade)
			filtros.Add("P.IndNovidade = 1");
		if (consulta.Midia)
			filtros.Add("P.IndMidia = 1");

		// Midia auxiliar e recomendacao se somam, como no PegadaMV.
		var extras = new List<string>();
		if (consulta.MidiaAuxiliar)
			extras.Add("IFNULL(P.IndMidiaAux, 0) = 1");
		if (consulta.Recomendacao)
			extras.Add("IFNULL(P.IndRecomendacao, 0) = 1");
		if (extras.Count > 0)
			filtros.Add($"({string.Join(" OR ", extras)})");

		if (consulta.InicioEstoqueFuturo is { } inicio)
		{
			parametros["Inicio"] = inicio.ToString("yyyy-MM-dd'T'00:00:00", CultureInfo.InvariantCulture);
			filtros.Add("VEP.DataDisponibilidade >= @Inicio");
		}

		if (consulta.FimEstoqueFuturo is { } fim)
		{
			parametros["Fim"] = fim.ToString("yyyy-MM-dd'T'23:59:00", CultureInfo.InvariantCulture);
			filtros.Add("VEP.DataDisponibilidade <= @Fim");
		}

		return string.Concat(filtros.Select(f => $" AND {f}"));
	}

	// ------------------------------------------------------------------ Linha selecionada

	public async Task<ResumoProntaEntrega> BuscarResumoAsync(ModeloProntaEntrega modelo) =>
		(await ConsultarAsync<ResumoProntaEntrega>("PE_RESUMO_GET", new { modelo.CodProduto, modelo.CodFabrica, CodPessoaCD })).FirstOrDefault() ?? new();

	public async Task<List<TipoPedido>> BuscarTiposPedidoAsync(string? codLinha) =>
		await ConsultarAsync<TipoPedido>("PE_TIPOS_PEDIDO_GET", new { CodPessoa = _sessaoService.UsuarioLogado?.CodPessoa, CodLinha = codLinha });

	/// <summary>Pares da linha depois de uma inclusao (o avulso soma o saldo da propria grade).</summary>
	public Task<int> BuscarParesAsync(ModeloProntaEntrega modelo) =>
		LerAsync<int>("PE_PARES_LINHA_GET", new { modelo.CodProduto, modelo.CodFabrica, modelo.DataDisponibilidade });

	/// <summary>Liberado para vender estoque futuro pelo app; os demais vao para o B2B.</summary>
	public async Task<bool> VendeEstoqueFuturoAsync() =>
		_sessaoService.UsuarioLogado is { CodPessoa.Length: > 0 } usuario
		&& await LerAsync<int>("PE_VENDE_ESTOQUE_FUTURO_GET", new { usuario.CodPessoa }) > 0;

	public async Task<GradeProntaEntrega> BuscarGradeAsync(ModeloProntaEntrega modelo, string? codPessoaCliente)
	{
		var pais = await BuscarPaisAsync(codPessoaCliente);

		// Todos os tamanhos do produto numa leitura so, em vez de uma por tamanho de cada caixa.
		var tamanhos = (await ConsultarAsync<Tamanho>("PE_TAMANHOS_GET", new { modelo.CodProduto, CodPais = pais }))
			.ToDictionary(t => (t.CodGrade, t.CodDerivacao), t => new TamanhoPE(t.Descricao, t.DescricaoPais));

		return modelo.EhAvulso
			? await MontarGradeAvulsaAsync(modelo, tamanhos, pais != PaisBrasil)
			: await MontarGradeCaixasAsync(modelo, tamanhos, pais != PaisBrasil);
	}

	private async Task<string> BuscarPaisAsync(string? codPessoaCliente) => string.IsNullOrEmpty(codPessoaCliente)
		? PaisBrasil
		: await LerAsync<string>("CAR_PAIS_CLIENTE_GET", new { CodPessoaCliente = codPessoaCliente }) ?? PaisBrasil;

	private async Task<GradeProntaEntrega> MontarGradeCaixasAsync(ModeloProntaEntrega modelo, Dictionary<(string?, string), TamanhoPE> tamanhos, bool estrangeiro)
	{
		var caixas = await ConsultarAsync<CaixaPE>("PE_GRADES_GET", new { modelo.CodProduto, modelo.CodFabrica, modelo.DataDisponibilidade });

		var porCaixa = caixas.Select(caixa => LerAgrupador(caixa.Agrupador)
			.GroupBy(t => Descrever(tamanhos, caixa.CodGrade, t.CodDerivacao))
			.ToDictionary(g => g.Key, g => g.Sum(t => t.Qtd))).ToList();

		var cabecalho = porCaixa.SelectMany(c => c.Keys).DistinctBy(t => t.Descricao).OrderBy(t => t.Descricao).ToList();
		for (var i = 0; i < caixas.Count; i++)
		{
			var pares = porCaixa[i].ToDictionary(p => p.Key.Descricao, p => p.Value);
			caixas[i].Pares = cabecalho.Select(t => pares.TryGetValue(t.Descricao, out var qtd) ? qtd : (int?)null).ToList();
			caixas[i].Solicitado = new GradeTamanho { Maximo = caixas[i].QtdCaixas };
		}

		return new GradeProntaEntrega(false, estrangeiro, cabecalho, caixas, []);
	}

	private async Task<GradeProntaEntrega> MontarGradeAvulsaAsync(ModeloProntaEntrega modelo, Dictionary<(string?, string), TamanhoPE> tamanhos, bool estrangeiro)
	{
		var saldos = (await BuscarSaldosAvulsosAsync(modelo))
			.SelectMany(s => s.Pares.Select(p => (s.Lote.CodGrade, CodDerivacao: p.Key, Pares: p.Value)))
			.GroupBy(s => s.CodDerivacao)
			.Select(g => (g.Key, Tamanho: Descrever(tamanhos, g.Last().CodGrade, g.Key), Pares: g.Sum(s => s.Pares)))
			.OrderBy(s => s.Tamanho.Descricao)
			.Select(s => new GradeTamanho
			{
				CodDerivacao = s.Key,
				Descricao = estrangeiro ? s.Tamanho.DescricaoPais : s.Tamanho.Descricao,
				Maximo = s.Pares,
			})
			.ToList();

		return new GradeProntaEntrega(true, estrangeiro, [], [], saldos);
	}

	private static TamanhoPE Descrever(Dictionary<(string?, string), TamanhoPE> tamanhos, string? codGrade, string codDerivacao) =>
		tamanhos.TryGetValue((codGrade, codDerivacao), out var tamanho) ? tamanho : new TamanhoPE(codDerivacao, codDerivacao);

	/// <summary>Distribuicao da caixa, gravada como "derivacao|pares|derivacao|pares".</summary>
	private static IEnumerable<(string CodDerivacao, int Qtd)> LerAgrupador(string? agrupador)
	{
		var partes = (agrupador ?? string.Empty).Split('|');
		for (var i = 0; i + 1 < partes.Length; i += 2)
		{
			if (decimal.TryParse(partes[i + 1], NumberStyles.Any, CultureInfo.InvariantCulture, out var qtd))
				yield return (partes[i], (int)qtd);
		}
	}

	// ------------------------------------------------------------------ Relatorio

	/// <summary>
	/// Grades de todo o estoque numa leitura so (o PegadaMV consulta item por item), pela chave produto, CD e
	/// disponibilidade, com os tamanhos do pais do cliente.
	/// </summary>
	public async Task<(bool Estrangeiro, Dictionary<(string, string, string), List<GradeImpressa>> Grades)> BuscarGradesRelatorioAsync(string? codPessoaCliente)
	{
		var pais = await BuscarPaisAsync(codPessoaCliente);
		var tamanhos = (await ConsultarAsync<Tamanho>("PE_PDF_TAMANHOS_GET", new { CodPais = pais })).ToDictionary(t => t.CodDerivacao);
		var linhas = await ConsultarAsync<LinhaRelatorio>("PE_PDF_GRADES_GET", new { });

		var grades = linhas
			.GroupBy(l => (l.CodProduto, l.CodFabrica, l.Disponibilidade))
			.ToDictionary(g => g.Key, g => g.Select(l => new GradeImpressa(l.QtdCaixas, LerAgrupador(l.Agrupador).Select(Descrever).ToList())).ToList());
		return (pais != PaisBrasil, grades);

		TamanhoImpresso Descrever((string CodDerivacao, int Qtd) par) => tamanhos.TryGetValue(par.CodDerivacao, out var t)
			? new TamanhoImpresso(t.Descricao, t.DescricaoPais, par.Qtd)
			: new TamanhoImpresso(par.CodDerivacao, par.CodDerivacao, par.Qtd);
	}

	private class LinhaRelatorio
	{
		public string CodProduto { get; set; } = string.Empty;
		public string CodFabrica { get; set; } = string.Empty;
		public string Disponibilidade { get; set; } = string.Empty;
		public string? Agrupador { get; set; }
		public int QtdCaixas { get; set; }
	}

	// ------------------------------------------------------------------ Separacao do estoque

	/// <summary>As primeiras caixas livres de cada grade pedida; cada caixa vira um item do carrinho.</summary>
	public async Task<List<ItemInclusao>> SepararCaixasAsync(ModeloProntaEntrega modelo, IEnumerable<CaixaPE> pedidas)
	{
		var itens = new List<ItemInclusao>();
		foreach (var caixa in pedidas.Where(c => c.Solicitado.Qtd > 0))
		{
			var lotes = await ConsultarAsync<LotePE>("PE_CAIXAS_GET", new
			{
				modelo.CodProduto,
				modelo.CodFabrica,
				modelo.DataDisponibilidade,
				caixa.ParesCaixa,
				caixa.Agrupador,
				Quantidade = caixa.Solicitado.Qtd,
			});

			itens.AddRange(lotes.Select(lote => CriarItem(lote, LerAgrupador(lote.Agrupador))));
		}

		return itens;
	}

	/// <summary>
	/// Divide os pares pedidos entre as caixas avulsas, na ordem do estoque; cada caixa usada vira um item com a parte
	/// dela. O saldo e lido de novo: se um tamanho nao tem mais o que foi pedido, devolve ele e o que restou.
	/// </summary>
	public async Task<(List<ItemInclusao> Itens, GradeTamanho? EmFalta, int Restante)> SepararAvulsosAsync(ModeloProntaEntrega modelo, IReadOnlyList<GradeTamanho> pedido)
	{
		var saldos = await BuscarSaldosAvulsosAsync(modelo);
		foreach (var tamanho in pedido.Where(t => t.Qtd > 0))
		{
			var saldo = saldos.Sum(s => s.Pares.GetValueOrDefault(tamanho.CodDerivacao));
			if (tamanho.Qtd > saldo)
				return ([], tamanho, saldo);
		}

		var faltam = pedido.Where(t => t.Qtd > 0).ToDictionary(t => t.CodDerivacao, t => t.Qtd);
		var itens = new List<ItemInclusao>();
		foreach (var (lote, pares) in saldos)
		{
			var retirados = new List<(string, int)>();
			foreach (var (codDerivacao, saldo) in pares)
			{
				var qtd = Math.Min(faltam.GetValueOrDefault(codDerivacao), saldo);
				if (qtd <= 0)
					continue;

				retirados.Add((codDerivacao, qtd));
				faltam[codDerivacao] -= qtd;
			}

			if (retirados.Count > 0)
				itens.Add(CriarItem(lote, retirados));
		}

		return (itens, null, 0);
	}

	private static ItemInclusao CriarItem(LotePE lote, IEnumerable<(string CodDerivacao, int Qtd)> pares) =>
		new(1, pares.Select(p => new GradeTamanho { CodDerivacao = p.CodDerivacao, CodGrade = lote.CodGrade ?? string.Empty, Qtd = p.Qtd }).ToList()) { Lote = lote };

	/// <summary>Pares de cada caixa avulsa menos os que ja estao em carrinho.</summary>
	private async Task<List<(LotePE Lote, Dictionary<string, int> Pares)>> BuscarSaldosAvulsosAsync(ModeloProntaEntrega modelo)
	{
		var lotes = await ConsultarAsync<LotePE>("PE_CAIXAS_AVULSAS_GET", new { modelo.CodProduto, modelo.CodFabrica });
		var vendidos = (await ConsultarAsync<Consumo>("PE_CONSUMO_AVULSO_GET", new { modelo.CodProduto }))
			.ToDictionary(c => (c.CodItemProntaEntrega, c.CodDerivacao), c => c.Qtd);

		return lotes.Select(lote => (lote, LerAgrupador(lote.Agrupador)
			.GroupBy(t => t.CodDerivacao)
			.ToDictionary(g => g.Key, g => Math.Max(0, g.Sum(t => t.Qtd) - vendidos.GetValueOrDefault((lote.CodItemProntaEntrega, g.Key)))))).ToList();
	}

	private class Tamanho
	{
		public string? CodGrade { get; set; }
		public string CodDerivacao { get; set; } = string.Empty;
		public string Descricao { get; set; } = string.Empty;
		public string DescricaoPais { get; set; } = string.Empty;
	}

	private class Consumo
	{
		public string CodItemProntaEntrega { get; set; } = string.Empty;
		public string CodDerivacao { get; set; } = string.Empty;
		public int Qtd { get; set; }
	}

	private async Task<List<T>> ConsultarAsync<T>(string nome, object valores, Dictionary<string, string>? fragmentos = null) where T : new()
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql(nome, "Query", valores, fragmentos);
		return await conexao.QueryAsync<T>(sql, parametros);
	}

	private async Task<T> LerAsync<T>(string nome, object valores)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql(nome, "Query", valores);
		return await conexao.ExecuteScalarAsync<T>(sql, parametros);
	}
}
