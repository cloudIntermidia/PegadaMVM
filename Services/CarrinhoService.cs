using System.Globalization;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;
using SQLite;

namespace PegadaMVM.Services;

/// <summary>Grade, tipo de pedido, semana e gravacao do item no carrinho, com as regras do detalhe do PegadaMV.</summary>
public class CarrinhoService
{
	private const string NaoQuebra = "-1";
	private const string PaisBrasil = "1";
	private const string TipoPessoaPreposto = "3";
	internal const string InstalacaoPadrao = "1";

	/// <summary>Tipos que juntam agrupamentos de linha diferentes no mesmo carrinho.</summary>
	private static readonly string[] TiposSemAgrupamento = ["23", "26", "27", "28"];

	private readonly DatabaseService _databaseService;
	private readonly ParametroSincronizacaoStore _parametros;

	public CarrinhoService(DatabaseService databaseService, ParametroSincronizacaoStore parametros)
	{
		_databaseService = databaseService;
		_parametros = parametros;
	}

	/// <summary>
	/// Tamanhos do produto, no pais do cliente. Sem nenhum tamanho traduzido para o pais, vale a grade brasileira.
	/// </summary>
	public async Task<List<GradeTamanho>> BuscarGradeAsync(string codProduto, string? codPessoaCliente)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var pais = await BuscarPaisAsync(conexao, codPessoaCliente);

		var grade = await BuscarGradePaisAsync(conexao, codProduto, pais);
		return pais != PaisBrasil && grade.All(g => string.IsNullOrEmpty(g.Descricao))
			? await BuscarGradePaisAsync(conexao, codProduto, PaisBrasil)
			: grade;
	}

	private static Task<List<GradeTamanho>> BuscarGradePaisAsync(SQLiteAsyncConnection conexao, string codProduto, string pais) =>
		ConsultarAsync<GradeTamanho>(conexao, "CAR_GRADE_TAMANHOS_PRODUTO_GET", new { CodProduto = codProduto, CodPais = pais });

	internal static async Task<string> BuscarPaisAsync(SQLiteAsyncConnection conexao, string? codPessoaCliente) =>
		await LerAsync<string>(conexao, "CAR_PAIS_CLIENTE_GET", new { CodPessoaCliente = codPessoaCliente }) ?? PaisBrasil;

	/// <summary>Tipos que a pessoa pode usar na linha do produto.</summary>
	public async Task<List<TipoPedido>> BuscarTiposPedidoAsync(string codPessoa, string? codLinha) =>
		await ConsultarAsync<TipoPedido>(await _databaseService.ObterConexaoAsync(), "CAR_TIPO_PEDIDO_POR_PESSOA_GET",
			new { CodPessoa = codPessoa, CodLinha = codLinha });

	/// <summary>Semanas das fabricas da linha, depois da data minima da linha ou, sem ela, do prazo do tipo de pedido.</summary>
	public async Task<List<SemanaProducao>> BuscarSemanasAsync(ModeloCatalogo produto, TipoPedido? tipo, string? codTabelaPreco)
	{
		var conexao = await _databaseService.ObterConexaoAsync();

		var dataMinima = await LerAsync<DateTime?>(conexao, "CAR_DATA_MINIMA_LINHA_GET", new { produto.CodLinha })
			?? await BuscarPrazoAsync(conexao, tipo?.CodTipoPedido ?? TipoPedido.Normal)
			?? DateTime.Today;

		const string filtroPrazo = """
			AND EXISTS (
				SELECT 1 FROM TBT_ITEM_TABELA_PRECO ITP
				WHERE ITP.CodProduto = @CodProduto AND ITP.CodTabelaPreco = @CodTabelaPreco
				  AND DataInicial >= ITP.DataEntregaInicial AND DataFinal <= ITP.DataEntregaFinal
			)
			""";

		var (sql, parametros) = ManagerQuery.MakeSql("CAR_SEMANAS_PRODUCAO_LISTA_GET", "Query",
			new { produto.CodLinha, DataMinima = dataMinima, produto.CodProduto, CodTabelaPreco = codTabelaPreco },
			new Dictionary<string, string> { ["FiltroPrazo"] = tipo?.ValidaPrazo == true ? filtroPrazo : string.Empty });
		return await conexao.QueryAsync<SemanaProducao>(sql, parametros);
	}

	private static async Task<DateTime?> BuscarPrazoAsync(SQLiteAsyncConnection conexao, string codTipoPedido)
	{
		var dias = await LerAsync<string>(conexao, "CAR_DIAS_PARAMETRO_TIPO_PEDIDO_GET", new { CodTipoPedido = codTipoPedido });
		return int.TryParse(dias, out var quantidade) ? DateTime.Today.AddDays(quantidade) : null;
	}

	/// <summary>O preco do produto na tabela ja venceu: so vende o que ha em estoque.</summary>
	public async Task<bool> PrecoVencidoAsync(string? codTabelaPreco, string codProduto) =>
		await LerAsync<int>(await _databaseService.ObterConexaoAsync(), "CAR_PRECO_VENCIDO_GET",
			new { CodTabelaPreco = codTabelaPreco, CodProduto = codProduto }) > 0;

	/// <summary>O tipo de pedido so aceita grade que feche um corrugado do modelo.</summary>
	public async Task<bool> ExigeCorrugadoAsync(string codTipoPedido) =>
		await LerAsync<int>(await _databaseService.ObterConexaoAsync(), "CAR_VALIDA_CORRUGADO_GET", new { CodTipoPedido = codTipoPedido }) > 0;

	/// <summary>Corrugados do modelo, na ordem do cadastro ("12|10").</summary>
	public async Task<List<int>> BuscarCorrugadosAsync(string codModelo)
	{
		var texto = await LerAsync<string>(await _databaseService.ObterConexaoAsync(), "CAR_TAMANHOS_CORRUGADO_GET", new { CodModelo = codModelo });
		return (texto ?? string.Empty).Split('|')
			.Select(t => int.TryParse(t.Trim(), out var tamanho) ? tamanho : 0)
			.Where(t => t > 0)
			.ToList();
	}

	public async Task<List<ClienteGrupoAtendimento>> BuscarClientesGrupoAsync(string codAtendimento) =>
		await ConsultarAsync<ClienteGrupoAtendimento>(await _databaseService.ObterConexaoAsync(), "CAR_CLIENTES_GRUPO_GET",
			new { CodAtendimento = codAtendimento });

	/// <summary>Sem codPessoaCliente, marca ou desmarca todos.</summary>
	public async Task MarcarClienteGrupoAsync(string codAtendimento, bool marcado, string codPessoaCliente = "-1")
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CAR_CLIENTE_GRUPO_MARCAR_UPDATE", "Command",
			new { CodAtendimento = codAtendimento, Marcado = marcado ? 1 : 0, CodPessoaCliente = codPessoaCliente });
		await conexao.ExecuteAsync(sql, parametros);
	}

	/// <summary>
	/// Grava os itens no carrinho aberto que serve para eles ou num novo. Tudo ou nada: uma falha nao deixa carrinho
	/// pela metade. Devolve o codigo do carrinho.
	/// </summary>
	public async Task<string> IncluirAsync(Atendimento atendimento, string codPessoaCliente, Usuario usuario, ContextoInclusao contexto, IReadOnlyList<ItemInclusao> itens)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var instalacao = await _parametros.ObterValorAsync("CODINSTALACAO");
		var pais = await BuscarPaisAsync(conexao, codPessoaCliente);

		var destino = new Destino(
			atendimento.CodAtendimento,
			codPessoaCliente,
			atendimento.CodTabelaPreco,
			CodAgrupamentoLinha: TiposSemAgrupamento.Contains(contexto.TipoPedido.CodTipoPedido)
				? NaoQuebra
				: await LerAsync<string>(conexao, "CAR_AGRUPAMENTO_LINHA_GET", new { contexto.Produto.CodLinha }) ?? NaoQuebra,
			ClienteBrasileiro: pais == PaisBrasil,
			CodInstalacao: string.IsNullOrEmpty(instalacao) ? InstalacaoPadrao : instalacao);

		var venda = new Venda(contexto.Produto.CodProduto, contexto.TipoPedido.CodTipoPedido, contexto.Produto.PrecoPor ?? 0,
			contexto.Semana.CodFabrica, contexto.Semana.CodSemana, contexto.Semana.DataInicial, contexto.CodGrade);
		return await GravarAsync(conexao, destino, usuario, venda, itens, c => BuscarCarrinhoAberto(c, destino, usuario, venda));
	}

	/// <summary>
	/// Itens da Pronta Entrega, cada um com a caixa do estoque de onde sai. Vao para o carrinho do mesmo CD e da mesma
	/// categoria de estoque (avulso, disponivel ou futuro).
	/// </summary>
	public async Task<string> IncluirProntaEntregaAsync(Atendimento atendimento, string codPessoaCliente, Usuario usuario, ContextoProntaEntrega contexto, IReadOnlyList<ItemInclusao> itens)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var instalacao = await _parametros.ObterValorAsync("CODINSTALACAO");
		var produto = contexto.Produto;

		var destino = new Destino(
			atendimento.CodAtendimento,
			codPessoaCliente,
			atendimento.CodTabelaPreco,
			CodAgrupamentoLinha: NaoQuebra,
			ClienteBrasileiro: true,
			CodInstalacao: string.IsNullOrEmpty(instalacao) ? InstalacaoPadrao : instalacao);

		// So o estoque futuro leva a data do lote; o avulso e gravado como disponivel.
		var futuro = DateTime.TryParseExact(produto.DataDisponibilidade, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data);
		var venda = new Venda(produto.CodProduto, contexto.TipoPedido.CodTipoPedido, produto.PrecoVenda ?? 0,
			produto.CodFabrica, CodSemana: null, DataEntrega: null, CodGrade: null,
			DataDisponibilidade: futuro ? data.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) : ModeloProntaEntrega.Disponivel,
			NomeLoja: string.IsNullOrWhiteSpace(contexto.NomeLoja) ? null : contexto.NomeLoja.Trim());
		var categoria = produto.EhAvulso ? ModeloProntaEntrega.Avulso : futuro ? "FUTURA" : ModeloProntaEntrega.Disponivel;

		return await GravarAsync(conexao, destino, usuario, venda, itens, c => LerCodigo(c, "PE_CARRINHO_QUEBRA_GET", new
		{
			destino.CodTabelaPreco,
			venda.CodFabrica,
			venda.CodTipoPedido,
			destino.CodPessoaCliente,
			CodPessoaRepresentante = Representante(usuario),
			CodPessoaPreposto = PrepostoDaQuebra(usuario),
			usuario.CodMarca,
			Categoria = categoria,
		}));
	}

	private static async Task<string> GravarAsync(SQLiteAsyncConnection conexao, Destino destino, Usuario usuario, Venda venda,
		IReadOnlyList<ItemInclusao> itens, Func<SQLiteConnection, string?> buscarCarrinhoAberto)
	{
		var codCarrinho = string.Empty;
		await conexao.RunInTransactionAsync(c =>
		{
			codCarrinho = buscarCarrinhoAberto(c) ?? CriarCarrinho(c, destino, usuario, venda);
			foreach (var item in itens)
				InserirItem(c, codCarrinho, destino, venda, item);

			AtualizarValores(c, codCarrinho);
		});
		return codCarrinho;
	}

	internal record Destino(string CodAtendimento, string CodPessoaCliente, string? CodTabelaPreco, string? CodAgrupamentoLinha, bool ClienteBrasileiro, string CodInstalacao);

	/// <summary>O que e igual em todos os itens gravados. A pronta entrega nao tem semana e a grade vem da caixa.</summary>
	internal record Venda(string CodProduto, string CodTipoPedido, decimal Preco, string CodFabrica, string? CodSemana, DateTime? DataEntrega, string? CodGrade,
		string? DataDisponibilidade = null, string? NomeLoja = null);

	private static string PrepostoDaQuebra(Usuario usuario) =>
		usuario.CodTipoPessoa == TipoPessoaPreposto ? usuario.CodPessoa : NaoQuebra;

	internal static string? Representante(Usuario usuario) =>
		usuario.CodTipoPessoa == TipoPessoaPreposto ? usuario.CodRepresentantePreposto : usuario.CodPessoa;

	/// <summary>
	/// quebraForCarrinho (PegadaIOS): fabricas diferentes so se juntam para cliente de fora do Brasil, e o preposto so
	/// separa carrinhos quando e ele que esta logado.
	/// </summary>
	private static string? BuscarCarrinhoAberto(SQLiteConnection c, Destino destino, Usuario usuario, Venda venda) =>
		LerCodigo(c, "CAR_CARRINHO_QUEBRA_GET", new
		{
			venda.CodSemana,
			destino.CodTabelaPreco,
			destino.CodAgrupamentoLinha,
			CodFabrica = destino.ClienteBrasileiro ? venda.CodFabrica : NaoQuebra,
			venda.CodTipoPedido,
			destino.CodPessoaCliente,
			CodPessoaRepresentante = Representante(usuario),
			CodPessoaPreposto = PrepostoDaQuebra(usuario),
			usuario.CodMarca,
		});

	internal static string? LerCodigo(SQLiteConnection c, string nome, object valores)
	{
		var (sql, parametros) = ManagerQuery.MakeSql(nome, "Query", valores);
		var codCarrinho = c.ExecuteScalar<string>(sql, parametros);
		return string.IsNullOrEmpty(codCarrinho) ? null : codCarrinho;
	}

	internal static string CriarCarrinho(SQLiteConnection c, Destino destino, Usuario usuario, Venda venda)
	{
		// "usuario.instalacao.N": dois aparelhos do mesmo usuario nunca geram o mesmo codigo.
		var prefixo = $"{usuario.CodUsuario}.{destino.CodInstalacao}.";
		var (sql, parametros) = ManagerQuery.MakeSql("CAR_PROXIMO_NUMERO_GET", "Query", new { Prefixo = prefixo });
		var codCarrinho = prefixo + c.ExecuteScalar<int>(sql, parametros);

		var linhas = Executar(c, "CAR_CARRINHO_INSERT", new
		{
			CodCarrinho = codCarrinho,
			usuario.CodMarca,
			destino.CodPessoaCliente,
			CodPessoaRepresentante = Representante(usuario),
			CodPessoaPreposto = usuario.CodPessoa,
			venda.CodTipoPedido,
			usuario.CodUsuario,
			destino.CodInstalacao,
			destino.CodTabelaPreco,
			venda.DataEntrega,
			venda.CodSemana,
			venda.CodFabrica,
			destino.CodAgrupamentoLinha,
			destino.CodAtendimento,
			Agora = DateTime.Now,
		});
		if (linhas == 0)
			throw new InvalidOperationException($"Atendimento {destino.CodAtendimento} nao encontrado.");

		Executar(c, "CAR_CARRINHO_NIVEL_INSERT", new { CodCarrinho = codCarrinho, venda.CodProduto });
		return codCarrinho;
	}

	internal static void InserirItem(SQLiteConnection c, string codCarrinho, Destino destino, Venda venda, ItemInclusao item)
	{
		var (sql, parametros) = ManagerQuery.MakeSql("CAR_NOVO_ID_ITEM_CARRINHO_GET", "Query", new { CodCarrinho = codCarrinho });
		var codItem = c.ExecuteScalar<int>(sql, parametros);

		(sql, parametros) = ManagerQuery.MakeSql("CAR_DESCONTOS_ITEM_GET", "Query",
			new { venda.CodProduto, destino.CodPessoaCliente, venda.CodTipoPedido });
		var descontos = c.Query<DescontoItem>(sql, parametros);

		var agora = DateTime.Now;
		Executar(c, "CAR_ITEM_CARRINHO_INSERT", new
		{
			CodCarrinho = codCarrinho,
			CodItemCarrinho = codItem,
			venda.CodProduto,
			CodGrade = item.Lote?.CodGrade ?? venda.CodGrade,
			item.QtdCaixa,
			QtdTotal = item.Pares,
			ValorUnitario = venda.Preco,
			destino.CodTabelaPreco,
			ItemSemGrade = item.Pares == 0 ? 1 : 0,
			PercDesc2 = Percentual(2),
			PercDesc3 = Percentual(3),
			PercDesc4 = Percentual(4),
			PercDesc5 = Percentual(5),
			Agora = agora,
			item.Lote?.CodItemProntaEntrega,
			venda.DataDisponibilidade,
			item.Lote?.Localizacao,
			venda.NomeLoja,
			item.Lote?.Agrupador,
		});

		foreach (var desconto in descontos)
			Executar(c, "CAR_ITEM_CARRINHO_DESC_INSERT", new
			{
				CodCarrinho = codCarrinho,
				CodItemCarrinho = codItem,
				desconto.CodDesconto,
				desconto.Acumulador,
				desconto.Percentual,
			});

		var sequencia = 0;
		foreach (var grade in item.Grades.Where(g => g.Qtd > 0))
			Executar(c, "CAR_GRADE_ITEM_CARRINHO_INSERT", new
			{
				CodCarrinho = codCarrinho,
				CodItemCarrinho = codItem,
				CodGradeItemCarrinho = ++sequencia,
				grade.CodDerivacao,
				grade.Qtd,
				Agora = agora,
			});

		// Incidencia no preco. Os demais ficam registrados no item, sem mudar o valor.
		decimal Percentual(int acumulador) =>
			descontos.FirstOrDefault(d => d.Acumulador == acumulador && d.Incidencia == "P")?.Percentual ?? 0;
	}

	private class DescontoItem
	{
		public long CodDesconto { get; set; }
		public int Acumulador { get; set; }
		public decimal Percentual { get; set; }
		public string? Incidencia { get; set; }
	}

	/// <summary>Descontos, markup e totais. Chamar depois de toda gravacao de item, na mesma transacao.</summary>
	internal static void AtualizarValores(SQLiteConnection c, string codCarrinho)
	{
		var (sql, _) = ManagerQuery.MakeSql("CAR_VALORES_UPDATE", "Command", new { CodCarrinho = codCarrinho });
		foreach (var comando in sql.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
			c.Execute(comando, Enumerable.Repeat<object>(codCarrinho, comando.Count(letra => letra == '?')).ToArray());
	}

	internal static int Executar(SQLiteConnection c, string nome, object valores)
	{
		var (sql, parametros) = ManagerQuery.MakeSql(nome, "Command", valores);
		return c.Execute(sql, parametros);
	}

	private static Task<List<T>> ConsultarAsync<T>(SQLiteAsyncConnection conexao, string nome, object valores) where T : new()
	{
		var (sql, parametros) = ManagerQuery.MakeSql(nome, "Query", valores);
		return conexao.QueryAsync<T>(sql, parametros);
	}

	private static Task<T> LerAsync<T>(SQLiteAsyncConnection conexao, string nome, object valores)
	{
		var (sql, parametros) = ManagerQuery.MakeSql(nome, "Query", valores);
		return conexao.ExecuteScalarAsync<T>(sql, parametros);
	}

	/// <summary>Carrinhos em digitacao e criticados do atendimento - numero no icone do Carrinho.</summary>
	public async Task<int> ContarCarrinhosAsync(string codAtendimento, Usuario usuario) =>
		await LerAsync<int>(await _databaseService.ObterConexaoAsync(), "CAR_QTD_CARRINHOS_GET", new
		{
			CodAtendimento = codAtendimento,
			usuario.CodUsuario,
			usuario.CodPessoa,
			CodMarca = usuario.CodMarca ?? string.Empty,
		});

	/// <summary>Icone de carrinho no Detalhe do Produto.</summary>
	public async Task<bool> ProdutoEstaNoCarrinhoAsync(string codAtendimento, string codProduto) =>
		await LerAsync<int>(await _databaseService.ObterConexaoAsync(), "CAR_PRODUTO_NO_CARRINHO_EXISTE_GET",
			new { CodAtendimento = codAtendimento, CodProduto = codProduto }) > 0;
}
