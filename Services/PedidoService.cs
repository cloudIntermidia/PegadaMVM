using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;
using SQLite;

namespace PegadaMVM.Services;

/// <summary>Consultas e gravacoes da tela de Pedidos (PedidoRepository do PegadaMV).</summary>
public partial class PedidoService(
	DatabaseService databaseService,
	ParametroSincronizacaoStore parametros,
	SyncApiClient syncApiClient,
	AtendimentoService atendimentoService)
{
	private const string PaisBrasil = "1";
	private const string TipoProntaEntrega = "7";
	private const string EmAnalise = "91";

	/// <summary>Representante ou preposto do pedido; o gerente ve os dos seus representantes.</summary>
	private const string Acesso = """
		((@CodTipoPessoa <> '1' AND (P.CodPessoaRepresentante IN (SELECT MC.CodPessoaRepresentante FROM TBT_MARCA_CLIENTE MC WHERE MC.CodPessoaRepresentante = @CodPessoa)
		                             OR P.CodPessoaPreposto = @CodPessoa))
		 OR (@CodTipoPessoa = '1' AND P.CodPessoaRepresentante IN (SELECT GV.CodPessoaRepresentante FROM TBT_GERENTE_VENDEDOR GV
		                                                                  INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaRepresentante = GV.CodPessoaRepresentante
		                                                            WHERE GV.CodPessoaGerente = @CodPessoa)))
		""";

	private async Task<List<T>> ConsultarAsync<T>(string nome, object? valores = null, IReadOnlyDictionary<string, string>? fragmentos = null) where T : new()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores, fragmentos);
		return await conexao.QueryAsync<T>(sql, valoresSql);
	}

	private async Task<string?> LerTextoAsync(string nome, object? valores = null)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores);
		return await conexao.ExecuteScalarAsync<string?>(sql, valoresSql);
	}

	private static string? DataSql(DateTime? data) => data?.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

	// ------------------------------------------------------------------ Lista

	/// <summary>HAB_CLIENTE_NEGOC: so consulta com cliente ou grupo escolhido.</summary>
	public async Task<bool> ExigeClienteAsync() => await LerTextoAsync("PED_EXIGE_CLIENTE_GET") == "S";

	public async Task<List<Pedido>> BuscarPedidosAsync(ConsultaPedidos consulta, Usuario usuario)
	{
		var valores = new Dictionary<string, object?>
		{
			["CodPessoa"] = usuario.CodPessoa,
			["CodTipoPessoa"] = usuario.CodTipoPessoa,
			["NotaFiscal"] = consulta.NotaFiscal,
			["Numero"] = consulta.Numero,
			["CadastroInicial"] = DataSql(consulta.CadastroInicial),
			["CadastroFinal"] = DataSql(consulta.CadastroFinal),
			["Referencia"] = consulta.Referencia,
		};

		var filtros = new List<string>();
		void Filtrar(string condicao, string nome, object? valor)
		{
			if (valor is null)
				return;
			filtros.Add($"AND {condicao}");
			valores[nome] = valor;
		}

		Filtrar("P.DataEmissao >= @EmissaoInicial", "EmissaoInicial", DataSql(consulta.EmissaoInicial));
		Filtrar("P.DataEmissao <= @EmissaoFinal", "EmissaoFinal", DataSql(consulta.EmissaoFinal));
		Filtrar("P.DataEntrega >= @EntregaInicial", "EntregaInicial", DataSql(consulta.EntregaInicial));
		Filtrar("P.DataEntrega <= @EntregaFinal", "EntregaFinal", DataSql(consulta.EntregaFinal));
		Filtrar("P.OrdemCompra LIKE '%' || @OrdemCompra || '%'", "OrdemCompra", consulta.OrdemCompra);
		Filtrar("CLI.CodPessoaCliente = @CodPessoaCliente", "CodPessoaCliente", consulta.CodPessoaCliente);
		Filtrar("CLI.CodGrupoCliente = @CodGrupoCliente", "CodGrupoCliente", consulta.CodGrupoCliente);
		Filtrar("P.CodPessoaPreposto = @CodPessoaVendedor", "CodPessoaVendedor", consulta.CodPessoaVendedor);
		Filtrar("P.CodMarca = @CodMarca", "CodMarca", string.IsNullOrEmpty(usuario.CodMarca) ? null : usuario.CodMarca);
		if (consulta.Situacoes.Count > 0)
			filtros.Add($"AND P.CodSituacaoPedido IN ({FiltroNivelSql.Lista(consulta.Situacoes, valores)})");
		if (consulta.Tipos.Count > 0)
			filtros.Add($"AND P.CodTipoPedido IN ({FiltroNivelSql.Lista(consulta.Tipos, valores)})");

		var niveis = CondicaoNiveis(consulta, valores);
		return await ConsultarAsync<Pedido>("PED_PEDIDOS_GET", valores, new Dictionary<string, string>
		{
			["Acesso"] = Acesso,
			["Filtros"] = string.Join("\n", filtros),
			["Niveis"] = niveis,
			["Referencia"] = consulta.Referencia is null ? string.Empty : "AND I.CodProduto LIKE '%' || @Referencia || '%'",
			["SemNiveis"] = niveis.Length == 0 ? "1" : "0",
			["SemReferencia"] = consulta.Referencia is null ? "1" : "0",
		});
	}

	/// <summary>O produto do item I precisa atender a todos os niveis filtrados.</summary>
	private static string CondicaoNiveis(ConsultaPedidos consulta, Dictionary<string, object?> valores) =>
		string.Join("\n", consulta.Niveis.Where(n => n.Value.Count > 0).Select(n =>
			$"AND EXISTS (SELECT 1 FROM TBT_NIVEL_PRODUTO NP WHERE NP.CodProduto = I.CodProduto AND {FiltroNivelSql.Condicao(n.Key, n.Value, valores, "NP")})"));

	// ------------------------------------------------------------------ Itens

	public async Task<List<ItemPedido>> BuscarItensAsync(Pedido pedido, ConsultaPedidos consulta, Usuario usuario)
	{
		var valores = new Dictionary<string, object?> { ["Codigo"] = pedido.Codigo, ["Referencia"] = consulta.Referencia };
		var niveis = CondicaoNiveis(consulta, valores);
		var itens = await ConsultarAsync<ItemPedido>(pedido.EhDoErp ? "PED_ITENS_PEDIDO_GET" : "PED_ITENS_CARRINHO_GET", valores,
			new Dictionary<string, string> { ["Niveis"] = niveis });
		if (itens.Count == 0)
			return itens;

		var grades = await BuscarGradesAsync(pedido, itens.ToDictionary(i => i.CodItemPedido, i => (i.DistribuicaoGrade, i.QtdCaixa)));
		foreach (var item in itens)
		{
			item.Grade = grades[item.CodItemPedido];
			item.DescontoTexto = TextoDesconto(item.Descontos, somar: pedido.EhDoErp);
			if (item.SemProduto)
				item.Descricao = DescricaoIndisponivel(item);
			if (usuario.IndControleComissao)
				item.PercComissaoItem = null;
		}

		return itens;
	}

	/// <summary>Codigo "modelo-cor-...": a segunda parte e a cor.</summary>
	private static string DescricaoIndisponivel(ItemPedido item)
	{
		var partes = item.CodProduto.Split('-');
		return partes.Length > 1 ? $"PRODUTO INDISPONÍVEL (COR {partes[1]})" : $"PRODUTO INDISPONÍVEL ({item.CodProduto})";
	}

	/// <summary>O ERP soma os percentuais; no carrinho um desconto e aplicado em cima do outro.</summary>
	private static string TextoDesconto(string? descontos, bool somar)
	{
		var percentuais = LerPercentuais(descontos);
		return somar
			? percentuais.Sum().ToString("0.##########", CultureInfo.InvariantCulture)
			: CarrinhoTelaService.Compor(percentuais).ToString("N2", FormatoCarrinho.PtBr);
	}

	public static List<decimal> LerPercentuais(string? descontos) =>
		(descontos ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries)
			.Select(d => decimal.TryParse(d, NumberStyles.Float, CultureInfo.InvariantCulture, out var valor) ? valor : 0)
			.ToList();

	// ------------------------------------------------------------------ Grades

	private async Task<string> BuscarPaisAsync(string codPessoaCliente)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var pais = await CarrinhoService.BuscarPaisAsync(conexao, codPessoaCliente);
		if (pais == PaisBrasil)
			return pais;

		// Pais sem nenhum tamanho cadastrado usa os brasileiros.
		var (sql, valores) = ManagerQuery.MakeSql("PED_QTD_TAMANHOS_PAIS_GET", "Query", new { CodPais = pais });
		return await conexao.ExecuteScalarAsync<int>(sql, valores) > 0 ? pais : PaisBrasil;
	}

	/// <summary>
	/// Tamanhos de cada item. O pedido do ERP traz a grade no proprio item, por caixa; sem ela, vale a tabela de grades.
	/// </summary>
	private async Task<Dictionary<string, List<GradeTamanho>>> BuscarGradesAsync(Pedido pedido, Dictionary<string, (string? Distribuicao, int Caixas)> itens)
	{
		var pais = await BuscarPaisAsync(pedido.CodPessoaCliente);
		var distribuicoes = itens.ToDictionary(i => i.Key, i => LerDistribuicao(i.Value.Distribuicao));

		var codigos = distribuicoes.Values.SelectMany(d => d).Select(d => d.CodDerivacao).Distinct().ToList();
		var tamanhos = new Dictionary<string, GradeTamanho>();
		if (codigos.Count > 0)
		{
			var valores = new Dictionary<string, object?> { ["CodPais"] = pais };
			var lista = FiltroNivelSql.Lista(codigos, valores);
			foreach (var tamanho in await ConsultarAsync<GradeTamanho>("PED_TAMANHOS_GET", valores, new Dictionary<string, string> { ["Codigos"] = lista }))
				tamanhos[tamanho.CodDerivacao] = tamanho;
		}

		ILookup<string, GradeItem>? gravadas = null;
		if (distribuicoes.Values.Any(d => d.Count == 0))
			gravadas = (await ConsultarAsync<GradeItem>(pedido.EhDoErp ? "PED_GRADES_PEDIDO_GET" : "PED_GRADES_CARRINHO_GET",
				new { pedido.Codigo, CodPais = pais })).ToLookup(g => g.CodItemPedido);

		return distribuicoes.ToDictionary(d => d.Key, d => d.Value.Count == 0
			? gravadas![d.Key].Cast<GradeTamanho>().ToList()
			: d.Value.Select((t, i) => new GradeTamanho
			{
				Sequencia = (i + 1).ToString(),
				CodDerivacao = t.CodDerivacao,
				Descricao = tamanhos.GetValueOrDefault(t.CodDerivacao)?.Descricao ?? " ",
				DescricaoOriginal = tamanhos.GetValueOrDefault(t.CodDerivacao)?.DescricaoOriginal,
				Qtd = t.Qtd * itens[d.Key].Caixas,
			}).ToList());
	}

	private static List<(string CodDerivacao, int Qtd)> LerDistribuicao(string? distribuicao) =>
		(distribuicao ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries)
			.Select(t => t.Split(':'))
			.Where(t => t.Length == 2 && t[0].Trim().Length > 0)
			.Select(t => (t[0].Trim(), decimal.TryParse(t[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var qtd) ? (int)qtd : 0))
			.ToList();

	/// <summary>Itens e grades do pedido do ERP para o PDF e a planilha.</summary>
	public async Task<(List<ItemCarrinho> Itens, Dictionary<int, List<GradeTamanho>> Grades)> BuscarImpressaoAsync(Pedido pedido)
	{
		var itens = await ConsultarAsync<ItemPedidoImpresso>("PED_IMPRESSAO_ITENS_GET", new { pedido.CodPedido, pedido.CodTabelaPreco });
		// No relatorio a grade e a de uma caixa, menos na pronta entrega.
		var porCaixa = pedido.CodTipoPedido != TipoProntaEntrega;
		var grades = await BuscarGradesAsync(pedido, itens.ToDictionary(i => i.CodItemCarrinho.ToString(), i => (i.DistribuicaoGrade, porCaixa ? 1 : i.QtdCaixa)));
		return (itens.Cast<ItemCarrinho>().ToList(), grades.ToDictionary(g => int.Parse(g.Key), g => g.Value));
	}

	/// <summary>Os mesmos itens com a grade completa, contando as caixas.</summary>
	public async Task<List<(ItemCarrinho Item, IReadOnlyList<GradeTamanho> Grade)>> BuscarItensPlanilhaAsync(Pedido pedido, List<ItemCarrinho> itens)
	{
		var grades = await BuscarGradesAsync(pedido, itens.ToDictionary(i => i.CodItemCarrinho.ToString(), i => ((i as ItemPedidoImpresso)?.DistribuicaoGrade, i.QtdCaixa)));
		return itens.Select(i => (i, (IReadOnlyList<GradeTamanho>)grades[i.CodItemCarrinho.ToString()])).ToList();
	}

	public Task<List<CabecalhoPlanilha>> BuscarCabecalhoPlanilhaAsync(Pedido pedido) =>
		ConsultarAsync<CabecalhoPlanilha>(pedido.EhDoErp ? "PED_CABECALHO_PEDIDO_GET" : "PED_CABECALHO_CARRINHO_GET", new { pedido.Codigo });

	public Task<List<NomesPlanilha>> BuscarNomesPlanilhaAsync(Pedido pedido) => ConsultarAsync<NomesPlanilha>("PED_NOMES_GET", new
	{
		pedido.CodPessoaCliente,
		pedido.CodCondicaoPagamento,
		pedido.CodPessoaRepresentante,
		pedido.CodPessoaPreposto,
		pedido.CodTipoPedido,
	});

	public async Task<ProdutoPedidoPlanilha?> BuscarProdutoPlanilhaAsync(string codProduto) =>
		(await ConsultarAsync<ProdutoPedidoPlanilha>("PED_PRODUTO_GET", new { CodProduto = codProduto })).FirstOrDefault();

	// ------------------------------------------------------------------ Informacoes e combos

	public async Task<InformacoesPedido> BuscarInformacoesAsync(Pedido pedido) =>
		(await ConsultarAsync<InformacoesPedido>(pedido.EhDoErp ? "PED_INFO_PEDIDO_GET" : "PED_INFO_CARRINHO_GET", new { pedido.Codigo })).FirstOrDefault() ?? new();

	public Task<List<OpcaoFiltro>> BuscarTiposAsync() => ConsultarAsync<OpcaoFiltro>("PED_TIPOS_GET");

	public Task<List<OpcaoFiltro>> BuscarNivelAsync(string codNivel) => ConsultarAsync<OpcaoFiltro>("PED_NIVEL_GET", new { CodNivel = codNivel });

	public Task<List<OpcaoFiltro>> BuscarGruposAsync(Usuario usuario) =>
		ConsultarAsync<OpcaoFiltro>("PED_GRUPOS_GET", new { usuario.CodPessoa, usuario.CodTipoPessoa });

	public Task<List<OpcaoFiltro>> BuscarVendedoresAsync(Usuario usuario) =>
		ConsultarAsync<OpcaoFiltro>("PED_VENDEDORES_GET", new { usuario.CodPessoa, usuario.CodTipoPessoa });

	/// <summary>So as situacoes que existem para o que ja esta filtrado.</summary>
	public Task<List<OpcaoFiltro>> BuscarSituacoesAsync(ConsultaPedidos consulta, Usuario usuario) =>
		ConsultarAsync<OpcaoFiltro>("PED_SITUACOES_GET", new
		{
			usuario.CodPessoa,
			usuario.CodTipoPessoa,
			consulta.NotaFiscal,
			consulta.Referencia,
			consulta.CodPessoaVendedor,
			consulta.CodPessoaCliente,
			consulta.CodGrupoCliente,
		});

	public Task<string?> BuscarLoginAsync(int codUsuario) => LerTextoAsync("PED_LOGIN_USUARIO_GET", new { CodUsuario = codUsuario });

	// ------------------------------------------------------------------ Editar

	/// <summary>
	/// Troca o carrinho deste aparelho pelo que esta no servidor. False se o servidor nao o devolver.
	/// </summary>
	public async Task<bool> AtualizarDoServidorAsync(Pedido pedido)
	{
		var url = await parametros.ObterValorAsync("UPLOADURL");
		if (string.IsNullOrWhiteSpace(url) || await syncApiClient.BuscarCarrinhoNoServidorAsync(url, pedido.CodCarrinho, pedido.CodUsuario ?? 0) is not { } carrinho)
			return false;

		if (!string.Equals(LerCampo(carrinho, "CodCarrinho"), pedido.CodCarrinho, StringComparison.OrdinalIgnoreCase))
			return false;

		await (await databaseService.ObterConexaoAsync()).RunInTransactionAsync(c => Substituir(c, pedido.CodCarrinho, carrinho));
		return true;
	}

	private static string? LerCampo(JsonElement objeto, string nome) =>
		objeto.EnumerateObject().FirstOrDefault(p => p.Name.Equals(nome, StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.String or JsonValueKind.Number } valor
			? valor.ToString()
			: null;

	private static void Substituir(SQLiteConnection c, string codCarrinho, JsonElement carrinho)
	{
		c.Execute("DELETE FROM TBT_GRADE_ITEM_CARRINHO WHERE CodCarrinho = ?", codCarrinho);
		c.Execute("DELETE FROM TBT_ITEM_CARRINHO WHERE CodCarrinho = ?", codCarrinho);
		foreach (var item in Lista(carrinho, "Itens"))
		{
			Inserir(c, "TBT_ITEM_CARRINHO", item);
			foreach (var grade in Lista(item, "Grades"))
				Inserir(c, "TBT_GRADE_ITEM_CARRINHO", grade);
		}

		var campos = CamposDaTabela(c, "TBT_CARRINHO", carrinho).Where(f => !f.Coluna.Equals("CodCarrinho", StringComparison.OrdinalIgnoreCase)).ToList();
		if (campos.Count > 0)
			c.Execute($"UPDATE TBT_CARRINHO SET {string.Join(", ", campos.Select(f => $"\"{f.Coluna}\" = ?"))} WHERE CodCarrinho = ?",
				[.. campos.Select(f => f.Valor!), codCarrinho]);
	}

	private static IEnumerable<JsonElement> Lista(JsonElement objeto, string nome) =>
		objeto.EnumerateObject().FirstOrDefault(p => p.Name.Equals(nome, StringComparison.OrdinalIgnoreCase)).Value is { ValueKind: JsonValueKind.Array } lista
			? lista.EnumerateArray()
			: [];

	private static void Inserir(SQLiteConnection c, string tabela, JsonElement linha)
	{
		var campos = CamposDaTabela(c, tabela, linha);
		if (campos.Count > 0)
			c.Execute($"INSERT OR REPLACE INTO {tabela} ({string.Join(", ", campos.Select(f => $"\"{f.Coluna}\""))}) VALUES ({string.Join(", ", campos.Select(_ => "?"))})",
				campos.Select(f => f.Valor!).ToArray());
	}

	/// <summary>So o que existe na tabela local: o servidor manda campos que este app nao tem.</summary>
	private static List<(string Coluna, object? Valor)> CamposDaTabela(SQLiteConnection c, string tabela, JsonElement linha)
	{
		var valores = linha.EnumerateObject().DistinctBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(p => p.Name, p => p.Value, StringComparer.OrdinalIgnoreCase);
		return c.GetTableInfo(tabela)
			.Where(t => valores.TryGetValue(t.Name, out var v) && v.ValueKind is not (JsonValueKind.Array or JsonValueKind.Object))
			.Select(t => (t.Name, ValorSql(valores[t.Name])))
			.ToList();
	}

	private static object? ValorSql(JsonElement valor) => valor.ValueKind switch
	{
		JsonValueKind.True => 1,
		JsonValueKind.False => 0,
		JsonValueKind.Number => valor.TryGetInt64(out var inteiro) ? inteiro : valor.GetDouble(),
		JsonValueKind.String => TextoSql(valor.GetString()!),
		_ => null,
	};

	/// <summary>Datas no formato do banco, venham em ISO ou como /Date(milissegundos)/.</summary>
	private static string TextoSql(string texto)
	{
		if (DataWcf().Match(texto) is { Success: true } wcf)
			return DataSql(DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(wcf.Groups[1].Value, CultureInfo.InvariantCulture)).LocalDateTime)!;
		return DataIso().IsMatch(texto) ? texto[..19] : texto.Replace("  ", string.Empty);
	}

	[GeneratedRegex(@"^/Date\((-?\d+)(?:[+-]\d{4})?\)/$")]
	private static partial Regex DataWcf();

	[GeneratedRegex(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d")]
	private static partial Regex DataIso();

	public async Task<SituacaoGravada?> BuscarSituacaoAsync(string codCarrinho) =>
		(await ConsultarAsync<SituacaoGravada>("PED_CARRINHO_SITUACAO_GET", new { CodCarrinho = codCarrinho })).FirstOrDefault();

	/// <summary>O carrinho volta para digitacao no atendimento do cliente, que fica em uso.</summary>
	public async Task<Atendimento> ReabrirAsync(Pedido pedido, string situacao, Usuario usuario)
	{
		var cliente = new Cliente { CodPessoaCliente = pedido.CodPessoaCliente, RazaoSocial = pedido.RazaoSocial ?? string.Empty };
		var atendimento = await atendimentoService.AbrirAtendimentoAsync(cliente, pedido.CodTabelaPreco ?? string.Empty, usuario);
		await (await databaseService.ObterConexaoAsync()).RunInTransactionAsync(c =>
		{
			CarrinhoService.Executar(c, "CAR_ATENDIMENTO_UPDATE", new { atendimento.CodAtendimento, pedido.CodCarrinho });
			CarrinhoService.Executar(c, "CAR_SITUACAO_UPDATE", new { CodSituacaoPedido = SituacaoCarrinho.Digitacao, pedido.CodCarrinho });
			if (situacao == EmAnalise)
				CarrinhoService.Executar(c, "PED_EM_ALOCACAO_UPDATE", new { pedido.CodCarrinho });
		});
		return atendimento;
	}

	/// <summary>Criticado (99) ou em analise (91).</summary>
	public static bool PodeEditar(string? situacao) => situacao is SituacaoCarrinho.Criticado or EmAnalise;

	private class GradeItem : GradeTamanho
	{
		public string CodItemPedido { get; set; } = string.Empty;
	}
}

/// <summary>Como o carrinho ficou depois de atualizado pelo servidor.</summary>
public class SituacaoGravada
{
	public string? Situacao { get; set; }
	public int QtdTotal { get; set; }
	public int QtdItens { get; set; }
}
