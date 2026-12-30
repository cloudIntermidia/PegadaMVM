using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using PegadaMVM.Data;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>
/// Pede ao servidor a planilha dos pedidos por e-mail (EnvioPedidoExcelService do PegadaMV). Campo sem valor nao vai no
/// JSON, menos os que o servidor exige.
/// </summary>
public class PlanilhaPedidoService(PedidoService pedidoService, CarrinhoTelaService carrinhoTelaService, SessaoService sessaoService,
	ParametroSincronizacaoStore parametros, SyncApiClient syncApiClient)
{
	private static readonly JsonSerializerOptions Opcoes = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	/// <summary>False se o servidor recusar.</summary>
	public async Task<bool> EnviarAsync(IReadOnlyList<Pedido> pedidos, string? emails, bool somenteDigitados)
	{
		var url = await parametros.ObterValorAsync("urlExportPedidoExcel");
		url = string.IsNullOrWhiteSpace(url) ? $"{await parametros.ObterValorAsync("UPLOADURL")}/putPedidoExcel" : url.Trim();
		return (await syncApiClient.EnviarPedidoPlanilhaAsync(url, await MontarJsonAsync(pedidos, emails, somenteDigitados))).Sucesso;
	}

	private async Task<string> MontarJsonAsync(IReadOnlyList<Pedido> pedidos, string? emails, bool somenteDigitados)
	{
		var lista = new List<Dictionary<string, object?>>();
		foreach (var pedido in pedidos)
			lista.Add(await MontarPedidoAsync(pedido, somenteDigitados ? emails ?? string.Empty : $"{pedido.Email};{emails}"));

		return JsonSerializer.Serialize(new Dictionary<string, object?>
		{
			["PEDIDOEXCEL"] = new Dictionary<string, object?> { ["LANGUAGE"] = Traducao.Instancia.Idioma, ["PEDIDOS"] = lista },
		}, Opcoes);
	}

	private async Task<Dictionary<string, object?>> MontarPedidoAsync(Pedido pedido, string emails)
	{
		var extra = (await pedidoService.BuscarCabecalhoPlanilhaAsync(pedido)).FirstOrDefault() ?? new();
		var nomes = (await pedidoService.BuscarNomesPlanilhaAsync(pedido)).FirstOrDefault() ?? new();
		var codUsuario = pedido.CodUsuario is null or 0 ? sessaoService.UsuarioLogado?.CodUsuario ?? 0 : pedido.CodUsuario.Value;

		var campos = new Dictionary<string, object?>
		{
			["CODPEDIDO"] = pedido.Codigo,
			["CODMARCA"] = pedido.CodMarca,
			["CODTIPOPEDIDO"] = pedido.CodTipoPedido,
			["CODSITUACAOPEDIDO"] = pedido.CodSituacaoPedido,
			["CODPESSOAREPRESENTANTE"] = pedido.CodPessoaRepresentante,
			["CODPESSOACLIENTE"] = pedido.CodPessoaCliente,
			["CODUSUARIO"] = Numero(codUsuario),
			["VALORTOTAL"] = Numero(pedido.ValorTotal),
			["VALORTOTALLIQUIDO"] = DuasCasas(pedido.ValorTotalLiquido),
			["EMAILNOTIFICACAO"] = emails,
			["QTDTOTAL"] = Numero(pedido.QtdTotal),
		};

		Incluir(campos, "CODTABELAPRECO", pedido.CodTabelaPreco);
		Incluir(campos, "CODPESSOAPREPOSTO", pedido.CodPessoaPreposto == "(null)" ? null : pedido.CodPessoaPreposto);
		Incluir(campos, "NUMEROPEDIDOCLIENTE", pedido.OrdemCompra);
		Incluir(campos, "DATAEMISSAO", Data(pedido.DataEmissao));
		Incluir(campos, "DATAENTREGA", Data(pedido.DataEntrega));
		Incluir(campos, "OBSERVACAO", Primeiro(pedido.Observacoes, extra.Observacoes));
		Incluir(campos, "CUSTOM1", Primeiro(pedido.CodSemana, extra.CodSemana));
		Incluir(campos, "CUSTOM2", extra.CodFabrica);
		Incluir(campos, "CUSTOM3", Primeiro(pedido.DiasBonificacao, extra.DiasBonificacao));
		Incluir(campos, "CUSTOM4", extra.CodTransportadora);
		Incluir(campos, "CUSTOM5", extra.CodRedespacho == "NULL" ? null : extra.CodRedespacho);
		// 2 = aceita faturamento antecipado.
		Incluir(campos, "CUSTOM9", Primeiro(pedido.AceitaFaturamentoAntecipado, extra.AceitaFaturamentoAntecipado) is { } antecipado ? antecipado == "2" ? "1" : "0" : null);
		Incluir(campos, "CODCONDICAOPAGAMENTO", pedido.CodCondicaoPagamento);
		Incluir(campos, "CNPJ", nomes.CNPJ);
		Incluir(campos, "RAZAOSOCIAL", nomes.RazaoSocial);
		Incluir(campos, "NOMEFANTASIA", nomes.NomeFantasia);
		Incluir(campos, "TELEFONECLIENTE", nomes.Telefone);
		Incluir(campos, "DESCRICAOCONDICAOPAGAMENTO", nomes.CondicaoPagamento);
		Incluir(campos, "REPRESENTANTE", nomes.Representante);
		Incluir(campos, "PREPOSTO", nomes.Preposto);
		Incluir(campos, "TIPOPEDIDO", nomes.TipoPedido);
		campos["ITENS"] = await MontarItensAsync(pedido);
		return campos;
	}

	private async Task<List<Dictionary<string, object?>>> MontarItensAsync(Pedido pedido)
	{
		var itens = pedido.EhDoErp ? (await pedidoService.BuscarImpressaoAsync(pedido)).Itens : await carrinhoTelaService.BuscarItensAsync(pedido.CodCarrinho);
		var lista = new List<Dictionary<string, object?>>();
		foreach (var (item, grade) in await pedidoService.BuscarItensPlanilhaAsync(pedido, itens))
		{
			var sequencia = item.CodItemCarrinho.ToString();
			var produto = await pedidoService.BuscarProdutoPlanilhaAsync(item.CodProduto);
			var campos = new Dictionary<string, object?>
			{
				["CODPEDIDO"] = pedido.Codigo,
				["SEQITEMPEDIDO"] = sequencia,
				["CODPRODUTO"] = item.CodProduto,
			};
			Incluir(campos, "DESCRICAOPRODUTO", produto?.Descricao);
			Incluir(campos, "CODFOTO", produto?.CodProdutoFoto);
			Incluir(campos, "CODGRADE", item.CodGrade);
			campos["QTDCAIXA"] = Numero(item.QtdCaixa);
			campos["QTDTOTAL"] = Numero(item.QtdTotal);
			campos["VALORUNITARIO"] = Numero(item.ValorUnitario);
			campos["VALORUNITARIOLIQUIDO"] = DuasCasas(item.ValorUnitarioLiquido);
			campos["VALORTOTALLIQUIDO"] = DuasCasas(item.ValorTotalLiquido);
			campos["PERCENTUALDESCONTO"] = Numero(item.PercDesc);
			campos["PERCENTUALDESCONTO1"] = Numero(item.PercDesc1);
			campos["PERCENTUALDESCONTO2"] = Numero(item.PercDesc2);
			campos["PERCENTUALDESCONTO3"] = Numero(item.PercDesc3);
			campos["PERCENTUALDESCONTO4"] = Numero(item.PercDesc4);
			campos["PERCENTUALDESCONTO5"] = Numero(item.PercDesc5);
			campos["CUSTOM1"] = Numero(item.QtdTotal);
			campos["GRADES"] = grade.Where(g => g.Qtd > 0).Select(g => new Dictionary<string, object?>
			{
				["CODPEDIDO"] = pedido.Codigo,
				["SEQITEMPEDIDO"] = sequencia,
				["SEQGRADEITEMPEDIDO"] = g.Sequencia,
				["CODDERIVACAO"] = g.CodDerivacao,
				["DESCRICAODERIVACAO"] = g.Descricao,
				["QTD"] = Numero(g.Qtd),
			}).ToList();
			lista.Add(campos);
		}

		return lista;
	}

	private static void Incluir(Dictionary<string, object?> campos, string nome, string? valor)
	{
		if (!string.IsNullOrEmpty(valor))
			campos[nome] = valor;
	}

	private static string? Primeiro(string? valor, string? alternativa) => !string.IsNullOrEmpty(valor) ? valor : string.IsNullOrEmpty(alternativa) ? null : alternativa;

	private static string? Data(DateTime? data) => data?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

	private static string Numero(decimal valor) => valor.ToString("0.##########", CultureInfo.InvariantCulture);

	private static string DuasCasas(decimal valor) => valor.ToString("0.00", CultureInfo.InvariantCulture);
}
