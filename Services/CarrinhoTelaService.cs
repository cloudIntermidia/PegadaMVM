using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;
using SQLite;

namespace PegadaMVM.Services;

/// <summary>Consultas e gravacoes da aba Carrinho (CarrinhoRepository e CarrinhoCommandHandler do PegadaMV).</summary>
public class CarrinhoTelaService(DatabaseService databaseService, ParametroSincronizacaoStore parametros, AtendimentoService atendimentoService)
{
	private async Task<List<T>> ConsultarAsync<T>(string nome, object valores) where T : new()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores);
		return await conexao.QueryAsync<T>(sql, valoresSql);
	}

	private async Task<T> LerAsync<T>(string nome, object valores)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores);
		return await conexao.ExecuteScalarAsync<T>(sql, valoresSql);
	}

	private async Task GravarAsync(Action<SQLiteConnection> acao) =>
		await (await databaseService.ObterConexaoAsync()).RunInTransactionAsync(acao);

	// ------------------------------------------------------------------ Leitura

	/// <summary>Carrinhos em digitacao e criticados do atendimento, com valores e totais recalculados.</summary>
	public async Task<List<Carrinho>> BuscarCarrinhosAsync(string codAtendimento, Usuario usuario)
	{
		var filtro = new { usuario.CodUsuario, usuario.CodPessoa, CodMarca = usuario.CodMarca ?? string.Empty, CodAtendimento = codAtendimento };
		var carrinhos = await ConsultarAsync<Carrinho>("CAR_CARRINHOS_GET", filtro);
		if (carrinhos.Count == 0)
			return carrinhos;

		var codigos = carrinhos.Select(c => c.CodCarrinho).ToList();
		try
		{
			await GravarAsync(c => codigos.ForEach(cod => CarrinhoService.AtualizarValores(c, cod)));
		}
		catch (Exception ex)
		{
			// Um carrinho com problema nao pode impedir o recalculo dos outros.
			LogTransmissao.RegistrarErro("Carrinho: recalculo em lote", ex);
			foreach (var cod in codigos)
			{
				try
				{
					await RecalcularAsync(cod);
				}
				catch (Exception erro)
				{
					LogTransmissao.RegistrarErro($"Carrinho: recalculo de {cod}", erro);
				}
			}
		}

		return await ConsultarAsync<Carrinho>("CAR_CARRINHOS_GET", filtro);
	}

	public Task RecalcularAsync(string codCarrinho) => GravarAsync(c => CarrinhoService.AtualizarValores(c, codCarrinho));

	public async Task<List<ItemCarrinho>> BuscarItensAsync(string codCarrinho)
	{
		var itens = await ConsultarAsync<ItemCarrinho>("CAR_ITENS_GET", new { CodCarrinho = codCarrinho });
		var descontos = (await BuscarDescontosAsync(codCarrinho)).ToLookup(d => d.CodItemCarrinho);
		foreach (var item in itens)
			item.DescontoTotal = Compor(descontos[item.CodItemCarrinho].Select(d => d.Percentual).Prepend(item.PercDesc1));
		return itens;
	}

	/// <summary>Um desconto em cima do outro: 10% e 5% dao 14,5%.</summary>
	public static decimal Compor(IEnumerable<decimal> percentuais) =>
		Math.Round((1 - percentuais.Aggregate(1m, (resto, p) => resto * (1 - p / 100))) * 100, 2, MidpointRounding.AwayFromZero);

	public Task<List<DescontoRegistrado>> BuscarDescontosAsync(string codCarrinho) =>
		ConsultarAsync<DescontoRegistrado>("CAR_DESCONTOS_REGISTRADOS_GET", new { CodCarrinho = codCarrinho });

	/// <summary>Tamanhos do item, no pais do cliente.</summary>
	public async Task<List<GradeTamanho>> BuscarGradeAsync(ItemCarrinho item, string codPessoaCliente)
	{
		var pais = await CarrinhoService.BuscarPaisAsync(await databaseService.ObterConexaoAsync(), codPessoaCliente);
		return await ConsultarAsync<GradeTamanho>("CAR_GRADE_ITEM_GET", new { CodPais = pais, item.CodCarrinho, item.CodItemCarrinho });
	}

	public async Task<bool> TemItemSemGradeAsync(string codCarrinho) =>
		await LerAsync<int>("CAR_QTD_ITENS_SEM_GRADE_GET", new { CodCarrinho = codCarrinho }) > 0;

	public Task<List<CriticaCarrinho>> BuscarCriticasAsync(string codCarrinho) =>
		ConsultarAsync<CriticaCarrinho>("CAR_CRITICAS_GET", new { CodCarrinho = codCarrinho });

	// ------------------------------------------------------------------ Itens

	public Task ExcluirItensAsync(string codCarrinho, IReadOnlyCollection<int> itens) => GravarAsync(c =>
	{
		RemoverItens(c, codCarrinho, itens);
		CarrinhoService.AtualizarValores(c, codCarrinho);
	});

	private static void RemoverItens(SQLiteConnection c, string codCarrinho, IEnumerable<int> itens)
	{
		foreach (var item in itens)
		{
			var chave = new { CodCarrinho = codCarrinho, CodItemCarrinho = item };
			CarrinhoService.Executar(c, "CAR_GRADE_ITEM_DELETE", chave);
			CarrinhoService.Executar(c, "CAR_ITEM_DESC_DELETE", chave);
			CarrinhoService.Executar(c, "CAR_ITEM_DELETE", chave);
		}
	}

	public Task EditarLojaAsync(IReadOnlyCollection<ItemCarrinho> itens, string? loja) => GravarAsync(c =>
	{
		foreach (var item in itens)
			CarrinhoService.Executar(c, "CAR_ITEM_LOJA_UPDATE", new { NomeLoja = loja, item.CodCarrinho, item.CodItemCarrinho });
	});

	/// <summary>Passa os itens para um carrinho novo, com as condicoes do atual. Devolve o codigo do novo.</summary>
	public async Task<string> DesmembrarAsync(string codCarrinho, IReadOnlyList<ItemCarrinho> itens, string codAtendimento, Usuario usuario)
	{
		var origem = (await ConsultarAsync<Origem>("CAR_ORIGEM_GET", new { CodCarrinho = codCarrinho })).First();
		var instalacao = await BuscarInstalacaoAsync();
		var novo = string.Empty;
		await GravarAsync(c =>
		{
			novo = CriarCarrinho(c, origem, codAtendimento, origem.CodPessoaCliente, instalacao, usuario, itens[0].CodProduto);
			CarrinhoService.Executar(c, "CAR_HERDAR_DESMEMBRADO_UPDATE", new { CodCarrinho = novo, CodCarrinhoOrigem = codCarrinho });

			var sequencia = 0;
			foreach (var item in itens)
				CopiadorItem.Copiar(c, codCarrinho, item.CodItemCarrinho, novo, ++sequencia, comGrade: true);

			RemoverItens(c, codCarrinho, itens.Select(i => i.CodItemCarrinho));
			CarrinhoService.AtualizarValores(c, novo);
			CarrinhoService.AtualizarValores(c, codCarrinho);
		});
		return novo;
	}

	private async Task<string> BuscarInstalacaoAsync()
	{
		var instalacao = await parametros.ObterValorAsync("CODINSTALACAO");
		return string.IsNullOrEmpty(instalacao) ? CarrinhoService.InstalacaoPadrao : instalacao;
	}

	private static string CriarCarrinho(SQLiteConnection c, Origem origem, string codAtendimento, string codPessoaCliente, string instalacao, Usuario usuario, string codProduto) =>
		CarrinhoService.CriarCarrinho(c,
			new CarrinhoService.Destino(codAtendimento, codPessoaCliente, origem.CodTabelaPreco, origem.CodAgrupamentoLinha, true, instalacao),
			usuario,
			new CarrinhoService.Venda(codProduto, origem.CodTipoPedido, 0, origem.CodFabrica!, origem.CodSemana, origem.DataEntrega, null));

	// ------------------------------------------------------------------ Copia

	/// <summary>
	/// Copia o carrinho para o atendimento do cliente (aberto se preciso), com o preco atual da tabela e os descontos do
	/// cliente escolhido. O atendimento em uso continua o mesmo.
	/// </summary>
	public async Task<string> CopiarAsync(Carrinho carrinho, Cliente cliente, string? codAtendimentoEmUso, Usuario usuario)
	{
		var origem = (await ConsultarAsync<Origem>("CAR_ORIGEM_GET", new { carrinho.CodCarrinho })).First();
		var itens = await ConsultarAsync<ItemCopia>("CAR_ITENS_COPIA_GET", new { origem.CodTabelaPreco, carrinho.CodCarrinho });
		var grades = (await ConsultarAsync<GradeTransmissao>("CAR_TRANS_GRADES_GET", new { carrinho.CodCarrinho })).ToLookup(g => g.CodItemCarrinho);
		if (itens.Count == 0)
			throw new InvalidOperationException($"Carrinho {carrinho.CodCarrinho} sem itens.");

		var instalacao = await BuscarInstalacaoAsync();
		var atendimento = await atendimentoService.AbrirAtendimentoAsync(cliente, origem.CodTabelaPreco ?? string.Empty, usuario);
		try
		{
			var novo = string.Empty;
			await GravarAsync(c =>
			{
				novo = CriarCarrinho(c, origem, atendimento.CodAtendimento, cliente.CodPessoaCliente, instalacao, usuario, itens[0].CodProduto);
				var destino = new CarrinhoService.Destino(atendimento.CodAtendimento, cliente.CodPessoaCliente, origem.CodTabelaPreco, origem.CodAgrupamentoLinha, true, instalacao);
				foreach (var item in itens)
				{
					var venda = new CarrinhoService.Venda(item.CodProduto, origem.CodTipoPedido, item.Preco, origem.CodFabrica!, origem.CodSemana, origem.DataEntrega, item.CodGrade);
					var tamanhos = grades[item.CodItemCarrinho].Select(g => new GradeTamanho { CodDerivacao = g.CodDerivacao ?? string.Empty, Qtd = g.Qtd }).ToList();
					CarrinhoService.InserirItem(c, novo, destino, venda, new ItemInclusao(Math.Max(1, item.QtdCaixa), tamanhos));
				}

				CarrinhoService.Executar(c, "CAR_HERDAR_COPIA_UPDATE", new { CodCarrinho = novo, CodCarrinhoOrigem = carrinho.CodCarrinho });
				CarrinhoService.AtualizarValores(c, novo);
			});
			return novo;
		}
		finally
		{
			// Abrir o atendimento do cliente o deixou em uso; volta para o da tela.
			if (codAtendimentoEmUso is not null && codAtendimentoEmUso != atendimento.CodAtendimento)
				await atendimentoService.AtivarAsync(codAtendimentoEmUso);
		}
	}

	// ------------------------------------------------------------------ Situacao

	public Task AlterarSituacaoAsync(string codCarrinho, string situacao, bool limparCriticas) => GravarAsync(c =>
	{
		CarrinhoService.Executar(c, "CAR_SITUACAO_UPDATE", new { CodSituacaoPedido = situacao, CodCarrinho = codCarrinho });
		if (limparCriticas)
			CarrinhoService.Executar(c, "CAR_CRITICAS_DELETE", new { CodCarrinho = codCarrinho });
	});

	/// <summary>Aceito pelo servidor: sai da lista de carrinhos.</summary>
	public Task GravarImplantadoAsync(string codCarrinho, string? codPedido, string situacao) => GravarAsync(c =>
	{
		CarrinhoService.Executar(c, "CAR_HISTORICO_INSERT", new { CodCarrinho = codCarrinho });
		CarrinhoService.Executar(c, "CAR_IMPLANTADO_UPDATE", new { CodPedido = codPedido, CodSituacaoPedido = situacao, CodCarrinho = codCarrinho });
		CarrinhoService.Executar(c, "CAR_CRITICAS_DELETE", new { CodCarrinho = codCarrinho });
	});

	/// <summary>Recusado com criticas: fica na lista com situacao 99.</summary>
	public Task GravarCriticasAsync(string codCarrinho, string? codPedido, IReadOnlyList<string?> criticas) => GravarAsync(c =>
	{
		const int tamanhoMaximo = 500;
		CarrinhoService.Executar(c, "CAR_IMPLANTADO_UPDATE", new { CodPedido = codPedido, CodSituacaoPedido = SituacaoCarrinho.Criticado, CodCarrinho = codCarrinho });
		CarrinhoService.Executar(c, "CAR_CRITICAS_DELETE", new { CodCarrinho = codCarrinho });
		for (var i = 0; i < criticas.Count; i++)
		{
			if (string.IsNullOrWhiteSpace(criticas[i]))
				continue;

			var texto = criticas[i]!.Replace('\'', '"');
			CarrinhoService.Executar(c, "CAR_CRITICA_INSERT", new
			{
				CodCarrinho = codCarrinho,
				SeqCritica = i + 1,
				Critica = texto.Length > tamanhoMaximo ? texto[..tamanhoMaximo] : texto,
			});
		}
	});

	private class Origem
	{
		public string CodPessoaCliente { get; set; } = string.Empty;
		public string? CodTabelaPreco { get; set; }
		public string? CodAgrupamentoLinha { get; set; }
		public string CodTipoPedido { get; set; } = string.Empty;
		public string? CodFabrica { get; set; }
		public string? CodSemana { get; set; }
		public DateTime? DataEntrega { get; set; }
	}

	private class ItemCopia
	{
		public int CodItemCarrinho { get; set; }
		public string CodProduto { get; set; } = string.Empty;
		public string CodGrade { get; set; } = string.Empty;
		public int QtdCaixa { get; set; }
		public decimal Preco { get; set; }
	}
}

/// <summary>TBT_GRADE_ITEM_CARRINHO como esta gravada.</summary>
public class GradeTransmissao
{
	public int CodItemCarrinho { get; set; }
	public int CodGradeItemCarrinho { get; set; }
	public string? CodDerivacao { get; set; }
	public int Qtd { get; set; }
}

/// <summary>Duplica um item do carrinho com todas as colunas, inclusive as que este app nao usa.</summary>
internal static class CopiadorItem
{
	public static void Copiar(SQLiteConnection c, string codOrigem, int itemOrigem, string codDestino, int itemDestino, bool comGrade)
	{
		CopiarLinhas("TBT_ITEM_CARRINHO", "CodItemCarrinho", "CodItemCarrinho = ?", itemDestino);
		CopiarLinhas("TBT_ITEM_CARRINHO_DESC", "SeqItemPedido", "SeqItemPedido NOT LIKE '%.%' AND CAST(SeqItemPedido AS INTEGER) = ?", itemDestino.ToString());
		if (comGrade)
			CopiarLinhas("TBT_GRADE_ITEM_CARRINHO", "CodItemCarrinho", "CodItemCarrinho = ?", itemDestino);

		void CopiarLinhas(string tabela, string colunaItem, string filtro, object novoItem)
		{
			var colunas = c.GetTableInfo(tabela).Select(t => t.Name).ToList();
			var valores = new List<object>();
			var expressoes = colunas.Select(coluna =>
			{
				if (coluna.Equals("CodCarrinho", StringComparison.OrdinalIgnoreCase))
				{
					valores.Add(codDestino);
					return "?";
				}

				if (coluna.Equals(colunaItem, StringComparison.OrdinalIgnoreCase))
				{
					valores.Add(novoItem);
					return "?";
				}

				return $"\"{coluna}\"";
			}).ToList();

			c.Execute(
				$"INSERT INTO {tabela} ({string.Join(", ", colunas.Select(coluna => $"\"{coluna}\""))}) " +
				$"SELECT {string.Join(", ", expressoes)} FROM {tabela} WHERE CodCarrinho = ? AND {filtro}",
				[.. valores, codOrigem, itemOrigem]);
		}
	}
}
