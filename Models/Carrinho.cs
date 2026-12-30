using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Situacoes do carrinho (TBT_SITUACAO_PEDIDO) usadas na tela.</summary>
public static class SituacaoCarrinho
{
	public const string Digitacao = "1";
	public const string EmProcessamento = "3";
	public const string Cancelado = "7";
	public const string CanceladoLocal = "77";
	public const string ClienteEmAnalise = "97";
	public const string Transmitido = "98";
	public const string Criticado = "99";
}

/// <summary>Uma linha da lista de carrinhos (CarrinhoCommandResult do PegadaMV).</summary>
public partial class Carrinho : ObservableObject
{
	public string CodCarrinho { get; set; } = string.Empty;
	public string? CodPedido { get; set; }
	public string CodPessoaCliente { get; set; } = string.Empty;
	public string CodTipoPedido { get; set; } = string.Empty;
	public string CodSituacaoPedido { get; set; } = string.Empty;
	public DateTime? DataEmissao { get; set; }
	public DateTime? DataEntrega { get; set; }
	public int QtdTotal { get; set; }
	public decimal ValorTotal { get; set; }
	public decimal ValorTotalLiquido { get; set; }
	public string? CodAtendimento { get; set; }
	public string? CifFob { get; set; }
	public decimal? PercentualComissaoRep { get; set; }
	public string? NomeFantasia { get; set; }
	public string? RazaoSocial { get; set; }
	public string? CNPJ { get; set; }
	public string? Email { get; set; }
	public string? CodGrupoCliente { get; set; }
	public string? CodGrupoClienteAtual { get; set; }
	public string? Situacao { get; set; }
	public string? CodTabelaPreco { get; set; }
	public string? CodCondicaoPagamento { get; set; }
	public string? CondicaoPagamento { get; set; }
	public int QtdParcela { get; set; }
	public string? TipoPedido { get; set; }
	public string? TipoPedidoValida { get; set; }
	public int IndValidaPrazo { get; set; }
	public bool IndBloqueado { get; set; }
	public string? CodPessoaRepresentante { get; set; }
	public string? Representante { get; set; }
	public string? Preposto { get; set; }
	public string? TelefoneRep { get; set; }

	/// <summary>Sem valor gravado, a preferencia do cliente (1); gravado, 2 = sim e 1 = nao.</summary>
	public string? AceitaFaturamentoParcial { get; set; }

	public string? FaturamentoParcialGravado { get; set; }
	public string? AceitaFaturamentoAntecipado { get; set; }
	public string? CodSemana { get; set; }
	public string? CodFabrica { get; set; }
	public int NaoPossuiGrade { get; set; }
	public int ClientePermiteAlterarCondicao { get; set; }
	public string? OrdemCompra { get; set; }
	public string? DiasBonificacao { get; set; }
	public string? DiasFatAntecipado { get; set; }
	public int DiasFatAntecipadoCliente { get; set; }
	public int CompraPrecoLiquido { get; set; }
	public bool PermiteAjustePreco { get; set; }
	public int? IndPrecoLiquido { get; set; }
	public string? CodClienteEntrega { get; set; }
	public string? SemanaFaturamento { get; set; }

	public string? ClienteUI => string.IsNullOrEmpty(CNPJ) ? RazaoSocial : $"{RazaoSocial}-CNPJ: {CNPJ}";
	public string ValorTotalTexto => ValorTotal.ToString("N2", FormatoCarrinho.PtBr);
	public string ValorTotalLiquidoTexto => ValorTotalLiquido.ToString("N2", FormatoCarrinho.PtBr);
	public bool EhProntaEntrega => TipoPedidoValida == "PE";
	public bool TemItemSemGrade => NaoPossuiGrade == 1;
	public bool Criticado => CodSituacaoPedido == SituacaoCarrinho.Criticado;

	/// <summary>Quem nao tem grupo so fecha junto com ele mesmo.</summary>
	public string? Grupo => string.IsNullOrWhiteSpace(CodGrupoCliente) ? CodGrupoClienteAtual : CodGrupoCliente;

	[ObservableProperty]
	private bool marcado;

	/// <summary>Linha cinza: a que tem os itens mostrados embaixo.</summary>
	[ObservableProperty]
	private bool destacado;
}

/// <summary>Uma linha da lista de itens (ItemCommandResult do PegadaMV).</summary>
public partial class ItemCarrinho : ObservableObject
{
	public string CodCarrinho { get; set; } = string.Empty;
	public int CodItemCarrinho { get; set; }
	public string CodProduto { get; set; } = string.Empty;
	public string? CodProdutoFoto { get; set; }
	public string? CodModelo { get; set; }
	public string? Descricao { get; set; }
	public string? DescricaoCompleta { get; set; }
	public string? Categoria { get; set; }
	public string? CodDeposito { get; set; }
	public string? CodKit { get; set; }
	public string? CodGrade { get; set; }
	public int QtdCaixa { get; set; }
	public int QtdTotal { get; set; }
	public int QtdTotalNaCaixa { get; set; }
	public decimal? PrecoPVL { get; set; }
	public decimal ValorUnitario { get; set; }
	public decimal ValorUnitarioLiquido { get; set; }
	public decimal ValorTotal { get; set; }
	public decimal ValorTotalLiquido { get; set; }
	public string? Moeda { get; set; }
	public decimal PercDesc { get; set; }
	public decimal PercDesc1 { get; set; }
	public decimal PercDesc2 { get; set; }
	public decimal PercDesc3 { get; set; }
	public decimal PercDesc4 { get; set; }
	public decimal PercDesc5 { get; set; }
	public string? NomeLoja { get; set; }
	public decimal? Markup { get; set; }
	public decimal? MarkupCliente { get; set; }
	public bool ItemSemGrade { get; set; }
	public string? DataDisponivel { get; set; }

	/// <summary>Financeiro composto com os descontos registrados; preenchido pelo CarrinhoTelaService.</summary>
	[SQLite.Ignore]
	public decimal DescontoTotal { get; set; }

	private bool MostraMarkup => Markup > 1;

	public string MarkupClienteTexto => MostraMarkup ? MarkupCliente?.ToString("#,##0.###", FormatoCarrinho.PtBr) ?? string.Empty : string.Empty;
	public string MarkupAplicadoTexto => MostraMarkup ? Markup?.ToString("N2", FormatoCarrinho.PtBr) ?? string.Empty : string.Empty;
	public string ValorUnitarioTexto => ValorUnitario.ToString("N2", FormatoCarrinho.PtBr);
	public string ValorUnitarioLiquidoTexto => ValorUnitarioLiquido.ToString("N2", FormatoCarrinho.PtBr);
	public string ValorTotalTexto => ValorTotal.ToString("N2", FormatoCarrinho.PtBr);
	public string ValorTotalLiquidoTexto => ValorTotalLiquido.ToString("N2", FormatoCarrinho.PtBr);
	public string DescontoTexto => DescontoTotal.ToString("0.00", FormatoCarrinho.PtBr);

	[ObservableProperty]
	private bool marcado;

	[ObservableProperty]
	private bool destacado;
}

public static class FormatoCarrinho
{
	public static readonly System.Globalization.CultureInfo PtBr = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");

	/// <summary>"R$ 1.234,56", sem arredondar; zero fica em branco.</summary>
	public static string Moeda(decimal valor) => valor == 0 ? string.Empty : (Math.Truncate(valor * 100) / 100).ToString("C", PtBr);
}

/// <summary>TBT_ITEM_CARRINHO_DESC.</summary>
public class DescontoRegistrado
{
	public string CodCarrinho { get; set; } = string.Empty;
	public int CodItemCarrinho { get; set; }
	public string? CodDesconto { get; set; }
	public int Acumulador { get; set; }
	public decimal Percentual { get; set; }
}

/// <summary>TBT_CRITICA_CARRINHO.</summary>
public class CriticaCarrinho
{
	public int SeqCritica { get; set; }
	public string? Critica { get; set; }
	public string? CodItemCarrinho { get; set; }
	public string? CodGradeItemCarrinho { get; set; }
}

/// <summary>TBT_CONDICAO_PAGAMENTO.</summary>
public class CondicaoPagamento
{
	public string Codigo { get; set; } = string.Empty;
	public string Descricao { get; set; } = string.Empty;
	public int QtdParcela { get; set; }
}

/// <summary>Precos do item na edicao do preco liquido.</summary>
public class PrecoItemCarrinho
{
	public string? Descricao { get; set; }
	public decimal ValorUnitario { get; set; }
	public decimal ValorUnitarioLiquido { get; set; }
	public decimal ValorUnitarioLiquidoOriginal { get; set; }
	public decimal? ValorUnitarioLiquidoDif { get; set; }
	public decimal? Markup { get; set; }
	public decimal? PrecoPVL { get; set; }
	public decimal PercDesc1 { get; set; }

	/// <summary>Quanto o representante pode baixar do liquido original deste cliente.</summary>
	public decimal PercentualAjuste { get; set; }
}
