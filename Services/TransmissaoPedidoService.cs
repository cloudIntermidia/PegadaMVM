using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services;

/// <summary>O que aconteceu com cada carrinho transmitido, pronto para as mensagens da tela.</summary>
public class ResultadoTransmissao
{
	/// <summary>Codigo do carrinho seguido do motivo.</summary>
	public List<string> Erros { get; } = [];

	/// <summary>Codigo do carrinho seguido das criticas.</summary>
	public List<string> Criticados { get; } = [];

	/// <summary>"carrinho" ou "carrinho - numero no servidor".</summary>
	public List<string> Enviados { get; } = [];

	/// <summary>Os que entram na pergunta do e-mail automatico; cliente novo fica de fora ate ser aprovado.</summary>
	public List<Carrinho> ParaEmail { get; } = [];
}

/// <summary>
/// Validacao e envio dos carrinhos (CarrinhoPageViewModel e ServiceUtility do PegadaMV): PutPedido, CheckPedido, que diz
/// se o pedido foi aceito, e putEnviaDescontos.
/// </summary>
public class TransmissaoPedidoService(
	DatabaseService databaseService,
	ParametroSincronizacaoStore parametros,
	SyncApiClient syncApiClient,
	CarrinhoTelaService carrinhoTelaService,
	FechamentoService fechamentoService,
	TransmissaoClienteService transmissaoClienteService,
	SessaoService sessaoService)
{
	private const string ChaveUploadUrl = "UPLOADURL";
	private const string ClienteEmDigitacao = "50";
	private const string RiscoEmAnalise = "4";
	private const string PedidoIncompleto = "ITM003";
	private const string PedidoComCritica = "ITM004";
	private const string TipoSemMinimoParcela = "23";
	private const string FormatoNumero = "0.##########";

	private static readonly JsonSerializerOptions OpcoesJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
	private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

	private static string T(string chave) => Traducao.Instancia[chave];

	private async Task<List<TLinha>> ConsultarAsync<TLinha>(string consulta, object filtro) where TLinha : new()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql(consulta, "Query", filtro);
		return await conexao.QueryAsync<TLinha>(sql, valores);
	}

	// ------------------------------------------------------------------ Validacao

	/// <summary>Primeiro problema que impede a transmissao, na ordem do PegadaIOS; null se puder ir.</summary>
	public async Task<string?> ValidarAsync(Carrinho carrinho)
	{
		var cod = carrinho.CodCarrinho;
		if (await carrinhoTelaService.TemItemSemGradeAsync(cod))
			return $"{T("TransmissaoMsgItensSemGrade")}{T("TransmissaoMsgPreenchaGradeFechamento")}";

		var itens = await carrinhoTelaService.BuscarItensAsync(cod);
		if (await ValidarDescontosAsync(cod, itens) is { } semDesconto)
			return semDesconto;

		if (await ValidarDescontoMaximoAsync(carrinho) is { } descontoMaximo)
			return descontoMaximo;

		if (carrinho.DataEntrega is not { } dataEntrega)
			return $"{T("TransmissaoMsgDataEntrega")} '{cod}'!";

		if (await fechamentoService.BuscarDataEstoqueFuturoAsync(cod) is { } dataMinima && dataMinima > dataEntrega.Date)
			return $"Data de entrega {Data(dataEntrega)} do carrinho {cod}, é menor que a data mínima {Data(dataMinima)} disponivel para o carrinho!";

		if (string.IsNullOrEmpty(carrinho.CodCondicaoPagamento))
			return $"{T("TransmissaoMsgCondPgto")} '{cod}'!";

		if (string.IsNullOrEmpty(carrinho.CifFob))
			return $"{T("TransmissaoMsgTipoFrete")} '{cod}'!";

		if (carrinho.CodTipoPedido != TipoSemMinimoParcela)
		{
			var minimoParcela = await fechamentoService.BuscarParametroAsync(carrinho.CodTipoPedido, FechamentoService.ParametroMinimoParcela);
			if (carrinho.QtdParcela > 0 && carrinho.ValorTotalLiquido / carrinho.QtdParcela < minimoParcela)
				return $"{T("TransmissaoMsgNaoPossivelTransmissao")} {cod} {T("TransmissaoMsgMinimoDuplicata")} ({minimoParcela.ToString("0.00", Invariante)})!";
		}

		var minimoPedido = await fechamentoService.BuscarParametroAsync(carrinho.CodTipoPedido, FechamentoService.ParametroMinimoPedido);
		if (carrinho.ValorTotalLiquido < minimoPedido)
			return $"{T("TransmissaoMsgMinimoPedido")} {carrinho.ValorTotalLiquido.ToString(FormatoNumero, Invariante)}{T("TransmissaoMsgMinimoPedido2")} {minimoPedido.ToString(FormatoNumero, Invariante)}{T("TransmissaoMsgMinimoPedido3")}";

		var quantidadeMinima = await fechamentoService.BuscarParametroAsync(carrinho.CodTipoPedido, FechamentoService.ParametroQuantidadeMinima);
		if (carrinho.QtdTotal < quantidadeMinima)
			return $"{T("TransmissaoMsgQtdMinima")} {quantidadeMinima.ToString(FormatoNumero, Invariante)}. ";

		if (dataEntrega.Date < DateTime.Today)
			return $"{T("TransmissaoMsgDataValida")} '{cod}' {T("TransmissaoMsgDataValida2")}";

		if (carrinho.IndValidaPrazo > 0)
		{
			foreach (var codProduto in itens.Select(i => i.CodProduto).Distinct())
				if ((await fechamentoService.BuscarSemanasAsync(carrinho, codProduto)).Count == 0)
					return $"Produto {codProduto} está fora do período de venda";
		}

		return null;
	}

	private static string Data(DateTime data) => data.ToString("dd/MM/yyyy", Invariante);

	/// <summary>Todo desconto aplicado no preco precisa do registro que vai junto no envio.</summary>
	private async Task<string?> ValidarDescontosAsync(string codCarrinho, List<ItemCarrinho> itens)
	{
		var registros = (await carrinhoTelaService.BuscarDescontosAsync(codCarrinho)).ToLookup(d => (d.CodItemCarrinho, d.Acumulador));
		foreach (var item in itens)
		{
			decimal[] niveis = [item.PercDesc2, item.PercDesc3, item.PercDesc4, item.PercDesc5];
			for (var i = 0; i < niveis.Length; i++)
				if (niveis[i] > 0 && (registros[(item.CodItemCarrinho, i + 2)].FirstOrDefault()?.Percentual ?? 0) == 0)
					return $"Não foi encontrado desconto para o item, {item.CodItemCarrinho} produto {item.CodProduto} ";
		}

		return null;
	}

	/// <summary>Preco liquido editado abaixo do que o cliente permite.</summary>
	private async Task<string?> ValidarDescontoMaximoAsync(Carrinho carrinho)
	{
		var total = (await ConsultarAsync<Liquido>("CAR_LIQUIDO_MINIMO_GET", new { carrinho.CodCarrinho })).FirstOrDefault();
		if (total?.Minimo is not { } totalMinimo || total.Total is not { } totalLiquido || totalMinimo <= totalLiquido)
			return null;

		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql("CLI_PERCENTUAL_AJUSTE_GET", "Query", new { carrinho.CodPessoaCliente });
		if (await conexao.ExecuteScalarAsync<string?>(sql, valores) is not { } texto)
			return T("CarrinhoMsgDescontoMaximoExcedidoPedido");

		var percentual = decimal.TryParse(texto.Trim(), NumberStyles.Number, Invariante, out var valor) ? valor : 0;
		foreach (var item in await ConsultarAsync<Liquido>("CAR_LIQUIDOS_ITENS_GET", new { carrinho.CodCarrinho }))
		{
			var original = item.Minimo ?? 0;
			var minimo = original - percentual * original / 100;
			var liquido = item.Total ?? 0;
			if (minimo <= liquido)
				continue;

			var alterado = Math.Round((minimo - liquido) / minimo * 100, 2, MidpointRounding.AwayFromZero);
			return $"{T("EdicaoPrecoItemMsgDescontoMaximo")} ({percentual.ToString(FormatoNumero, Invariante)}%)\n" +
				$" {T("EdicaoPrecoItemMsgPercentualAlterado")} ({alterado.ToString("0.##", Invariante)}%)";
		}

		return null;
	}

	// ------------------------------------------------------------------ Envio

	/// <summary>
	/// Envia um a um. O cadastro de cliente ainda nao enviado vai antes do pedido dele; se ele falhar, ou a rede cair, o
	/// envio para ali, e o que ja foi aceito continua no resultado.
	/// </summary>
	public async Task<ResultadoTransmissao> TransmitirAsync(IReadOnlyList<Carrinho> carrinhos)
	{
		var resultado = new ResultadoTransmissao();
		foreach (var carrinho in carrinhos)
		{
			try
			{
				await TransmitirAsync(carrinho, resultado);
			}
			catch (Exception ex)
			{
				LogTransmissao.RegistrarErro($"Transmitir: {carrinho.CodCarrinho}", ex);
				resultado.Erros.Add(carrinho.CodCarrinho);
				resultado.Erros.Add(ex.Message);
				break;
			}
		}

		return resultado;
	}

	private async Task TransmitirAsync(Carrinho carrinho, ResultadoTransmissao resultado)
	{
		var cod = carrinho.CodCarrinho;
		var cliente = (await ConsultarAsync<ClienteTransmissao>("CLI_SITUACAO_TRANSMISSAO_GET", new { carrinho.CodPessoaCliente })).FirstOrDefault();
		var clienteNovo = cliente?.CodSituacaoCliente == ClienteEmDigitacao;
		if (clienteNovo)
		{
			if (sessaoService.UsuarioLogado is { } usuario)
				await transmissaoClienteService.PrepararAsync(usuario);
			await transmissaoClienteService.TransmitirAsync([new OpcaoFiltro { Codigo = carrinho.CodPessoaCliente, Descricao = cliente!.RazaoSocial ?? string.Empty }]);
		}

		var (envio, retorno) = await EnviarAsync(cod);
		await EnviarDescontosAsync(cod);

		var situacao = retorno.Situacao?.Trim();
		if (situacao == "[]")
			situacao = null;

		if (retorno.Sucesso && situacao == SituacaoCarrinho.Criticado)
			await CriticarAsync((retorno.Excecao ?? string.Empty).Split('|'));
		else if (!retorno.Sucesso && retorno.CodMensagem == PedidoIncompleto)
			await CriticarAsync([T("TransmissaoMsgPedidoIncompleto")]);
		else if (!retorno.Sucesso && retorno.CodMensagem == PedidoComCritica)
			await CriticarAsync([retorno.Excecao]);
		else if (!retorno.Sucesso)
		{
			resultado.Erros.Add(cod);
			var motivo = new[] { retorno.Excecao, envio.Excecao, retorno.CodMensagem }.FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
			if (motivo is not null)
				resultado.Erros.Add(motivo);
		}
		else
		{
			var codPedido = retorno.Codigo;
			if (string.IsNullOrWhiteSpace(situacao))
				situacao = SituacaoCarrinho.Transmitido;
			if (clienteNovo && cliente!.CodClasseRisco == RiscoEmAnalise)
				situacao = SituacaoCarrinho.ClienteEmAnalise;

			await carrinhoTelaService.GravarImplantadoAsync(cod, codPedido, situacao);
			resultado.Enviados.Add(string.IsNullOrWhiteSpace(codPedido) || codPedido == cod ? cod : $"{cod} - {codPedido}");
			carrinho.CodPedido = codPedido;
			if (!clienteNovo)
				resultado.ParaEmail.Add(carrinho);
		}

		async Task CriticarAsync(IReadOnlyList<string?> criticas)
		{
			await carrinhoTelaService.GravarCriticasAsync(cod, string.IsNullOrWhiteSpace(retorno.Codigo) ? null : retorno.Codigo, criticas);
			resultado.Criticados.Add(cod);
			resultado.Criticados.AddRange(criticas.OfType<string>().Where(c => !string.IsNullOrWhiteSpace(c)));
		}
	}

	private async Task<(RetornoEnvio Envio, RetornoEnvio Confirmacao)> EnviarAsync(string codCarrinho)
	{
		var url = await parametros.ObterValorAsync(ChaveUploadUrl) ?? string.Empty;
		var json = await MontarJsonAsync(codCarrinho);

		LogTransmissao.Registrar($"TransmitirPedido: {codCarrinho} JSON {json}");
		var envio = await syncApiClient.EnviarPedidoAsync(url, json);
		LogTransmissao.Registrar($"TransmitirPedido: {codCarrinho} retorno {envio}");

		var confirmacao = await syncApiClient.ConfirmarPedidoAsync(url, JsonSerializer.Serialize(new { CODCARRINHO = codCarrinho }, OpcoesJson));
		LogTransmissao.Registrar($"ValidaTransmitirPedido: {codCarrinho} retorno {confirmacao}");
		return (envio, confirmacao);
	}

	/// <summary>Uma falha aqui so vai para o log: o pedido ja foi aceito ou recusado.</summary>
	private async Task EnviarDescontosAsync(string codCarrinho)
	{
		try
		{
			var descontos = await carrinhoTelaService.BuscarDescontosAsync(codCarrinho);
			if (descontos.Count == 0)
				return;

			var json = JsonSerializer.Serialize(new
			{
				ITENS_DESC = descontos.Select(d => new
				{
					CODCARRINHO = d.CodCarrinho,
					SEQITEMPEDIDO = d.CodItemCarrinho.ToString(Invariante),
					CODDESCONTO = d.CodDesconto,
					ACUMULADOR = d.Acumulador.ToString(Invariante),
					PERCENTUALDESCONTO = d.Percentual.ToString("0.############", Invariante),
				}),
			}, OpcoesJson);
			var retorno = await syncApiClient.EnviarDescontosAsync(await parametros.ObterValorAsync(ChaveUploadUrl) ?? string.Empty, json);
			LogTransmissao.Registrar($"EnviaDescontos: {codCarrinho} JSON {json} retorno {retorno}");
		}
		catch (Exception ex)
		{
			LogTransmissao.RegistrarErro($"EnviaDescontos: {codCarrinho}", ex);
		}
	}

	/// <summary>
	/// Cancelamento de um carrinho que o servidor ja conhece (99): vai como pedido na situacao 7. Sem resposta, volta a 99
	/// e a excecao sobe para a tela.
	/// </summary>
	public async Task CancelarCriticadoAsync(string codCarrinho)
	{
		await carrinhoTelaService.AlterarSituacaoAsync(codCarrinho, SituacaoCarrinho.Cancelado, limparCriticas: false);
		try
		{
			await EnviarAsync(codCarrinho);
		}
		catch (Exception ex)
		{
			LogTransmissao.RegistrarErro($"Cancelar: {codCarrinho} voltou para 99", ex);
			await carrinhoTelaService.AlterarSituacaoAsync(codCarrinho, SituacaoCarrinho.Criticado, limparCriticas: false);
			throw;
		}

		await carrinhoTelaService.AlterarSituacaoAsync(codCarrinho, SituacaoCarrinho.Cancelado, limparCriticas: true);
	}

	// ------------------------------------------------------------------ JSON

	/// <summary>WcfPedidoModelInput do PegadaMV: o servidor espera estes nomes, inclusive os campos vazios.</summary>
	private async Task<string> MontarJsonAsync(string codCarrinho)
	{
		var filtro = new { CodCarrinho = codCarrinho };
		var c = (await ConsultarAsync<LinhaCarrinho>("CAR_TRANS_CARRINHO_GET", filtro)).First();
		var itens = await ConsultarAsync<LinhaItem>("CAR_TRANS_ITENS_GET", filtro);
		var grades = (await ConsultarAsync<GradeTransmissao>("CAR_TRANS_GRADES_GET", filtro)).ToLookup(g => g.CodItemCarrinho);
		var descontos = await carrinhoTelaService.BuscarDescontosAsync(codCarrinho);

		var situacao = c.CodSituacaoPedido == SituacaoCarrinho.Cancelado ? c.CodSituacaoPedido
			: (c.CodPessoaCliente ?? string.Empty).Contains('.') ? SituacaoCarrinho.ClienteEmAnalise
			: SituacaoCarrinho.EmProcessamento;

		return JsonSerializer.Serialize(new
		{
			PEDIDOVENDA = new
			{
				CODCARRINHO = c.CodCarrinho,
				CODMARCA = c.CodMarca,
				CODTABELAPRECO = c.CodTabelaPreco,
				CODTIPOPEDIDO = c.CodTipoPedido,
				CODSITUACAOPEDIDO = situacao,
				CODPESSOAREPRESENTANTE = c.CodPessoaRepresentante,
				CODPESSOAPREPOSTO = c.CodPessoaPreposto,
				CODPESSOACLIENTE = c.CodPessoaCliente,
				CODUSUARIO = c.CodUsuario,
				NUMEROPEDIDOCLIENTE = c.OrdemCompra,
				CODPEDIDO = c.CodCarrinho,
				CODATENDIMENTO = c.CodAtendimento,
				DATAEMISSAO = c.DataEmissao?.ToString("yyyy-MM-dd", Invariante),
				DATAENTREGA = c.DataEntrega?.ToString("yyyy-MM-dd", Invariante),
				VALORTOTAL = c.ValorTotal,
				VALORTOTALLIQUIDO = c.ValorTotalLiquido,
				EMAILNOTIFICACAO = (string?)null,
				OBSERVACAO = c.Observacoes,
				QTDTOTAL = c.QtdTotal,
				CUSTOM1 = c.CodSemana,
				CUSTOM2 = c.CodFabrica,
				CUSTOM4 = c.CodTransportadora,
				CUSTOM12 = c.CodAgrupamentoLinha,
				CUSTOM20 = "IPAD",
				CODINSTALACAO = c.CodInstalacao,
				CODCONDICAOESPECIAL = c.CodCondicaoEspecial,
				CODPAISGRADE = c.CodPaisGrade,
				CODCONDICAOPAGAMENTO = c.CodCondicaoPagamento,
				INDPRECOLIQUIDO = c.IndPrecoLiquido,
				ITENS = itens.Select(i => new
				{
					CODCARRINHO = c.CodCarrinho,
					SEQITEMPEDIDO = i.CodItemCarrinho,
					CODPRODUTO = i.CodProduto,
					CODGRADE = i.CodGrade,
					QTDCAIXA = i.QtdCaixa,
					QTDTOTAL = i.QtdTotal,
					VALORUNITARIO = i.ValorUnitario,
					VALORUNITARIOLIQUIDO = i.ValorUnitarioLiquido,
					VALORTOTALLIQUIDO = (decimal?)null,
					MARKUP = i.Markup,
					VALORUNITARIOLIQUIDODIF = i.ValorUnitarioLiquidoDif,
					VALORUNITARIOLIQUIDOORIGINAL = i.ValorUnitarioLiquidoOriginal,
					CUSTOM1 = i.QtdTotal?.ToString(Invariante),
					CUSTOM2 = i.NomeLoja,
					CUSTOM3 = i.DataDisponibilidade != ModeloProntaEntrega.Disponivel
						&& DateTime.TryParse(i.DataDisponibilidade, Invariante, DateTimeStyles.None, out var data) ? Data(data) : null,
					CUSTOM4 = i.Estabelecimento,
					CUSTOM5 = i.Localizacao,
					CODITEMPRONTAENTREGA = i.CodItemProntaEntrega,
					CODCOLECAO = (string?)null,
					CODINSTALACAO = c.CodInstalacao,
					PERCENTUALDESCONTO = i.PercDesc,
					PERCENTUALDESCONTO1 = i.PercDesc1,
					PERCENTUALDESCONTO2 = i.PercDesc2,
					PERCENTUALDESCONTO3 = i.PercDesc3,
					PERCENTUALDESCONTO4 = i.PercDesc4,
					PERCENTUALDESCONTO5 = i.PercDesc5,
					GRADES = grades[i.CodItemCarrinho].Select(g => new
					{
						CODCARRINHO = c.CodCarrinho,
						SEQITEMPEDIDO = g.CodItemCarrinho,
						SEQGRADEITEMPEDIDO = g.CodGradeItemCarrinho,
						CODDERIVACAO = g.CodDerivacao,
						QTD = g.Qtd,
						CODINSTALACAO = c.CodInstalacao,
					}),
				}),
				ITENS_DESC = descontos.Select(d => new
				{
					CODCARRINHO = d.CodCarrinho,
					SEQITEMPEDIDO = d.CodItemCarrinho,
					CODDESCONTO = d.CodDesconto,
					ACUMULADOR = d.Acumulador.ToString(Invariante),
					PERCENTUALDESCONTO = d.Percentual,
				}),
			},
		}, OpcoesJson);
	}

	private class Liquido
	{
		public decimal? Minimo { get; set; }
		public decimal? Total { get; set; }
	}

	private class ClienteTransmissao
	{
		public string? RazaoSocial { get; set; }
		public string? CodSituacaoCliente { get; set; }
		public string? CodClasseRisco { get; set; }
	}

	private class LinhaCarrinho
	{
		public string CodCarrinho { get; set; } = string.Empty;
		public string? CodMarca { get; set; }
		public string? CodTabelaPreco { get; set; }
		public string? CodTipoPedido { get; set; }
		public string? CodSituacaoPedido { get; set; }
		public string? CodPessoaRepresentante { get; set; }
		public string? CodPessoaPreposto { get; set; }
		public string? CodPessoaCliente { get; set; }
		public string? CodUsuario { get; set; }
		public string? OrdemCompra { get; set; }
		public string? CodAtendimento { get; set; }
		public DateTime? DataEmissao { get; set; }
		public DateTime? DataEntrega { get; set; }
		public decimal? ValorTotal { get; set; }
		public decimal? ValorTotalLiquido { get; set; }
		public string? Observacoes { get; set; }
		public int? QtdTotal { get; set; }
		public string? CodSemana { get; set; }
		public string? CodFabrica { get; set; }
		public string? CodTransportadora { get; set; }
		public string? CodAgrupamentoLinha { get; set; }
		public string? CodInstalacao { get; set; }
		public string? CodCondicaoEspecial { get; set; }
		public string? CodPaisGrade { get; set; }
		public string? CodCondicaoPagamento { get; set; }
		public int IndPrecoLiquido { get; set; }
	}

	private class LinhaItem
	{
		public int CodItemCarrinho { get; set; }
		public string? CodProduto { get; set; }
		public string? CodGrade { get; set; }
		public int? QtdCaixa { get; set; }
		public int? QtdTotal { get; set; }
		public decimal? ValorUnitario { get; set; }
		public decimal? ValorUnitarioLiquido { get; set; }
		public decimal? PercDesc { get; set; }
		public decimal? PercDesc1 { get; set; }
		public decimal? PercDesc2 { get; set; }
		public decimal? PercDesc3 { get; set; }
		public decimal? PercDesc4 { get; set; }
		public decimal? PercDesc5 { get; set; }
		public string? NomeLoja { get; set; }
		public string? DataDisponibilidade { get; set; }
		public string? Estabelecimento { get; set; }
		public string? Localizacao { get; set; }
		public decimal? Markup { get; set; }
		public decimal? ValorUnitarioLiquidoDif { get; set; }
		public decimal? ValorUnitarioLiquidoOriginal { get; set; }
		public string? CodItemProntaEntrega { get; set; }
	}
}
