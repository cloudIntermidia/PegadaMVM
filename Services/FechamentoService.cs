using System.Globalization;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>O que o Fechamento grava, igual em todos os carrinhos marcados; comissao e preco liquido variam por carrinho.</summary>
public record DadosFechamento(
	string CodCondicaoPagamento, DateTime DataEntrega, bool FaturamentoAntecipado, bool FaturamentoParcial, string? CodSemana,
	string? DiasBonificacao, string? OrdemCompra, int DiasFatAntecipado, string? CodClienteEntrega);

/// <summary>Condicoes, semanas e regras do Fechamento; as mesmas consultas validam a transmissao.</summary>
public class FechamentoService(DatabaseService databaseService)
{
	private const string ParametroPrazo = "1";
	public const string ParametroMinimoParcela = "2";
	public const string ParametroQuantidadeMinima = "4";
	public const string ParametroMinimoPedido = "20";

	private async Task<List<T>> ConsultarAsync<T>(string nome, object? valores = null, Dictionary<string, string>? fragmentos = null) where T : new()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores, fragmentos);
		return await conexao.QueryAsync<T>(sql, valoresSql);
	}

	private async Task<T> LerAsync<T>(string nome, object valores)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Query", valores);
		return await conexao.ExecuteScalarAsync<T>(sql, valoresSql);
	}

	public Task<List<OpcaoFiltro>> BuscarCondicoesAsync() => ConsultarAsync<OpcaoFiltro>("CAR_CONDICOES_GET");

	public async Task<CondicaoPagamento?> BuscarCondicaoAsync(string codigo) =>
		(await ConsultarAsync<CondicaoPagamento>("CAR_CONDICAO_CODIGO_GET", new { CodCondicaoPagamento = codigo })).FirstOrDefault();

	public async Task<CondicaoPagamento?> BuscarCondicaoDoClienteAsync(string codPessoaCliente) =>
		(await ConsultarAsync<CondicaoPagamento>("CAR_CONDICAO_CLIENTE_GET", new { CodPessoaCliente = codPessoaCliente })).FirstOrDefault();

	public Task<List<OpcaoFiltro>> BuscarClientesEntregaAsync(string codPessoaCliente) =>
		ConsultarAsync<OpcaoFiltro>("CAR_CLIENTES_ENTREGA_GET", new { CodPessoaCliente = codPessoaCliente });

	public async Task<OpcaoFiltro?> BuscarClienteAsync(string codPessoaCliente) =>
		(await ConsultarAsync<OpcaoFiltro>("CAR_CLIENTE_CODIGO_GET", new { CodPessoaCliente = codPessoaCliente })).FirstOrDefault();

	/// <summary>Valor numerico de um parametro do tipo de pedido; 0 se nao houver.</summary>
	public async Task<decimal> BuscarParametroAsync(string codTipoPedido, string codParametro)
	{
		var texto = await LerAsync<string>("CAR_PARAMETRO_TIPO_PEDIDO_GET", new { CodTipoPedido = codTipoPedido, CodParametro = codParametro });
		return decimal.TryParse(texto?.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var valor) ? valor : 0;
	}

	/// <summary>Depois da data minima das linhas do carrinho ou, sem ela, do prazo do tipo de pedido.</summary>
	private async Task<DateTime> BuscarDataMinimaAsync(Carrinho carrinho) =>
		LerData(await LerAsync<string>("CAR_DATA_MINIMA_GET", new { carrinho.CodCarrinho }))
		?? DateTime.Today.AddDays((double)await BuscarParametroAsync(carrinho.CodTipoPedido, ParametroPrazo));

	private static DateTime? LerData(string? texto) =>
		DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out var data) ? data.Date : null;

	/// <summary>Semanas que servem para o carrinho ou, com codProduto, para um produto dele.</summary>
	public async Task<List<SemanaProducao>> BuscarSemanasAsync(Carrinho carrinho, string? codProduto = null)
	{
		var fabricas = (await ConsultarAsync<FabricaCarrinho>("CAR_FABRICAS_CARRINHO_GET", new { carrinho.CodCarrinho }))
			.Select(f => f.CodFabrica).Distinct().ToList();
		if (carrinho.EhProntaEntrega && codProduto is null && !string.IsNullOrEmpty(carrinho.CodFabrica))
			fabricas = [carrinho.CodFabrica];
		if (fabricas.Count == 0)
			return [];

		var consulta = carrinho.IndValidaPrazo != 1 ? "CAR_SEMANAS_PADRAO_GET"
			: codProduto is null ? "CAR_SEMANAS_PRAZO_CARRINHO_GET" : "CAR_SEMANAS_PRAZO_PRODUTO_GET";

		var valores = new Dictionary<string, object?>
		{
			["DataMinima"] = (await BuscarDataMinimaAsync(carrinho)).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
			["CodTabelaPreco"] = carrinho.CodTabelaPreco,
			["CodCarrinho"] = carrinho.CodCarrinho,
			["CodProduto"] = codProduto,
		};
		for (var i = 0; i < fabricas.Count; i++)
			valores[$"Fabrica{i}"] = fabricas[i];

		return await ConsultarAsync<SemanaProducao>(consulta, valores,
			new Dictionary<string, string> { ["Fabricas"] = string.Join(", ", fabricas.Select((_, i) => $"@Fabrica{i}")) });
	}

	public async Task<SemanaProducao?> BuscarSemanaAsync(string codSemana) =>
		(await ConsultarAsync<SemanaProducao>("CAR_SEMANA_CODIGO_GET", new { CodSemana = codSemana })).FirstOrDefault();

	/// <summary>Maior data em que os itens de estoque futuro ficam disponiveis.</summary>
	public async Task<DateTime?> BuscarDataEstoqueFuturoAsync(string codCarrinho) =>
		LerData(await LerAsync<string>("CAR_DATAS_ESTOQUE_FUTURO_GET", new { CodCarrinho = codCarrinho }));

	/// <summary>Null se o tipo de pedido nao aceitar esses dias a mais.</summary>
	public async Task<decimal?> BuscarAbatimentoComissaoAsync(string codTipoPedido, string dias) =>
		(await ConsultarAsync<PrazoAdicional>("CAR_PRAZO_ADICIONAL_GET", new { CodTipoPedido = codTipoPedido, DiasPrazoAdicional = dias }))
			.FirstOrDefault()?.AbatimentoComissao;

	public Task<decimal> BuscarComissaoAsync(string codPessoa) => LerAsync<decimal>("CAR_COMISSAO_PESSOA_GET", new { CodPessoa = codPessoa });

	/// <summary>Grava todos ou nenhum.</summary>
	public async Task SalvarAsync(DadosFechamento dados, IEnumerable<(string CodCarrinho, decimal? Comissao, int? IndPrecoLiquido)> carrinhos) =>
		await (await databaseService.ObterConexaoAsync()).RunInTransactionAsync(c =>
		{
			foreach (var (codCarrinho, comissao, indPrecoLiquido) in carrinhos)
			{
				var linhas = CarrinhoService.Executar(c, "CAR_FECHAMENTO_UPDATE", new
				{
					dados.CodCondicaoPagamento,
					DataEntrega = dados.DataEntrega.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
					FaturamentoAntecipado = dados.FaturamentoAntecipado ? "2" : "1",
					FaturamentoParcial = dados.FaturamentoParcial ? "2" : "1",
					dados.CodSemana,
					PercentualComissaoRep = comissao,
					dados.DiasBonificacao,
					dados.OrdemCompra,
					dados.DiasFatAntecipado,
					IndPrecoLiquido = indPrecoLiquido,
					dados.CodClienteEntrega,
					CodCarrinho = codCarrinho,
				});
				if (linhas == 0)
					throw new InvalidOperationException(Idiomas.Traducao.Instancia["FechamentoMsgErroPersistir"]);

				CarrinhoService.AtualizarValores(c, codCarrinho);
			}
		});

	private class FabricaCarrinho
	{
		public string CodFabrica { get; set; } = string.Empty;
	}

	private class PrazoAdicional
	{
		public decimal AbatimentoComissao { get; set; }
	}
}
