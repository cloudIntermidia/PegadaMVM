using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using SQLite;

namespace PegadaMVM.Services;

/// <summary>Grade e preco de um item ja no carrinho (EdicaoGradeItemRepository e ItemCarrinhoAcoesRepository do PegadaMV).</summary>
public class EdicaoItemCarrinhoService(DatabaseService databaseService)
{
	private async Task<List<T>> ConsultarAsync<T>(string nome, ItemCarrinho item) where T : new()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql(nome, "Query", Chave(item));
		return await conexao.QueryAsync<T>(sql, valores);
	}

	private async Task<T> LerAsync<T>(string nome, ItemCarrinho item)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql(nome, "Query", Chave(item));
		return await conexao.ExecuteScalarAsync<T>(sql, valores);
	}

	private static object Chave(ItemCarrinho item) => new { item.CodCarrinho, item.CodItemCarrinho };

	private static int LerInteiro(SQLiteConnection c, string nome, object valores)
	{
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores);
		return c.ExecuteScalar<int>(sql, valoresSql);
	}

	// ------------------------------------------------------------------ Grade

	/// <summary>Item do Estoque Avulso da Pronta Entrega, vendido por par.</summary>
	public async Task<bool> EhAvulsoAsync(ItemCarrinho item) => await LerAsync<int>("CAR_ITEM_AVULSO_GET", item) > 0;

	/// <summary>Todos os tamanhos da grade do item, com o que ja foi pedido.</summary>
	public async Task<List<GradeTamanho>> BuscarGradeAsync(ItemCarrinho item, string codPessoaCliente)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var pais = await CarrinhoService.BuscarPaisAsync(conexao, codPessoaCliente);
		var (sql, valores) = ManagerQuery.MakeSql("CAR_GRADE_EDITAVEL_GET", "Query", new { CodPais = pais, item.CodCarrinho, item.CodItemCarrinho });
		return await conexao.QueryAsync<GradeTamanho>(sql, valores);
	}

	/// <summary>O tamanho brasileiro: e o que identifica o mesmo tamanho em grades diferentes.</summary>
	public static string? Numeracao(GradeTamanho tamanho) => tamanho.DescricaoOriginal ?? tamanho.Descricao;

	/// <summary>Pares da caixa avulsa por tamanho, menos os que estao em outros itens.</summary>
	public async Task<Dictionary<string, int>> BuscarMaximosAvulsoAsync(ItemCarrinho item)
	{
		var partes = (await LerAsync<string>("CAR_AVULSO_AGRUPADOR_GET", item) ?? string.Empty).Split('|');
		var vendidos = (await ConsultarAsync<GradeTamanho>("CAR_AVULSO_OUTROS_ITENS_GET", item)).ToDictionary(g => g.CodDerivacao, g => g.Qtd);

		var maximos = new Dictionary<string, int>();
		for (var i = 0; i + 1 < partes.Length; i += 2)
		{
			var derivacao = partes[i].Trim();
			if (derivacao.Length > 0 && int.TryParse(partes[i + 1].Trim(), out var pares))
				maximos[derivacao] = Math.Max(0, maximos.GetValueOrDefault(derivacao) + pares);
		}

		foreach (var (derivacao, pares) in vendidos)
			if (maximos.TryGetValue(derivacao, out var maximo))
				maximos[derivacao] = Math.Max(0, maximo - pares);
		return maximos;
	}

	/// <summary>
	/// Grava a mesma numeracao em varios itens. Com caixas, a primeira substitui a grade do item e as demais viram itens
	/// novos. As grades sao casadas pela numeracao: o codigo do tamanho muda de uma grade para outra. Devolve quantos
	/// itens foram criados.
	/// </summary>
	public async Task<int> SalvarGradeAsync(IReadOnlyList<ItemCarrinho> itens, string codPessoaCliente, IReadOnlyList<GradeTamanho> grade, IReadOnlyList<ItemInclusao>? caixas)
	{
		var numeracoes = new List<(ItemCarrinho Item, List<GradeTamanho> Tamanhos)>();
		foreach (var item in itens)
			numeracoes.Add((item, await BuscarGradeAsync(item, codPessoaCliente)));

		var novos = 0;
		await (await databaseService.ObterConexaoAsync()).RunInTransactionAsync(c =>
		{
			foreach (var (item, tamanhos) in numeracoes)
			{
				var primeira = caixas?[0];
				foreach (var caixa in caixas?.Skip(1) ?? [])
				{
					var codigo = LerInteiro(c, "CAR_NOVO_ID_ITEM_CARRINHO_GET", new { item.CodCarrinho });
					CopiadorItem.Copiar(c, item.CodCarrinho, item.CodItemCarrinho, item.CodCarrinho, codigo, comGrade: false);
					GravarGrade(c, item.CodCarrinho, codigo, tamanhos, caixa.Grades, caixa.QtdCaixa);
					novos++;
				}

				GravarGrade(c, item.CodCarrinho, item.CodItemCarrinho, tamanhos, primeira?.Grades ?? grade, primeira?.QtdCaixa);
			}

			foreach (var codCarrinho in itens.Select(i => i.CodCarrinho).Distinct())
				CarrinhoService.AtualizarValores(c, codCarrinho);
		});
		return novos;
	}

	private static void GravarGrade(SQLiteConnection c, string codCarrinho, int codItem, IReadOnlyList<GradeTamanho> tamanhos, IReadOnlyList<GradeTamanho> grade, int? qtdCaixa)
	{
		foreach (var tamanho in tamanhos)
		{
			var pares = grade.FirstOrDefault(g => Numeracao(g) == Numeracao(tamanho))?.Qtd ?? 0;
			var linhas = CarrinhoService.Executar(c, "CAR_GRADE_ITEM_QTD_UPDATE", new { Qtd = pares, CodCarrinho = codCarrinho, CodItemCarrinho = codItem, tamanho.CodDerivacao });
			if (linhas > 0 || pares == 0)
				continue;

			CarrinhoService.Executar(c, "CAR_GRADE_ITEM_CARRINHO_INSERT", new
			{
				CodCarrinho = codCarrinho,
				CodItemCarrinho = codItem,
				CodGradeItemCarrinho = LerInteiro(c, "CAR_PROXIMA_GRADE_ITEM_GET", new { CodCarrinho = codCarrinho, CodItemCarrinho = codItem }),
				tamanho.CodDerivacao,
				Qtd = pares,
				Agora = DateTime.Now,
			});
		}

		CarrinhoService.Executar(c, "CAR_ITEM_QUANTIDADE_UPDATE", new
		{
			QtdTotal = grade.Sum(g => g.Qtd),
			QtdCaixa = qtdCaixa,
			CodCarrinho = codCarrinho,
			CodItemCarrinho = codItem,
		});
	}

	// ------------------------------------------------------------------ Preco

	public async Task<PrecoItemCarrinho?> BuscarPrecoAsync(ItemCarrinho item) =>
		(await ConsultarAsync<PrecoItemCarrinho>("CAR_PRECO_ITEM_GET", item)).FirstOrDefault();

	public async Task SalvarPrecoAsync(ItemCarrinho item, decimal valor, decimal? markup) =>
		await (await databaseService.ObterConexaoAsync()).RunInTransactionAsync(c =>
		{
			CarrinhoService.Executar(c, "CAR_PRECO_ITEM_UPDATE", new { Markup = markup, Valor = valor, item.CodCarrinho, item.CodItemCarrinho });
			CarrinhoService.AtualizarValores(c, item.CodCarrinho);
		});
}
