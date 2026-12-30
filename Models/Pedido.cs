using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Uma linha da tela de Pedidos: pedido do ERP (Origem P) ou carrinho ainda sem pedido (Origem C).</summary>
public class Pedido : Carrinho
{
	public const string DoErp = "P";

	private static readonly Color CorDestaque = Color.FromArgb("#D9D9D9");

	public string Origem { get; set; } = string.Empty;
	public int? CodUsuario { get; set; }
	public string? CodMarca { get; set; }
	public string? CodPessoaPreposto { get; set; }
	public string? Observacoes { get; set; }
	public int QtdTotalItens { get; set; }
	public decimal ValorTotalItens { get; set; }
	public int QtdTotalItensFiltrados { get; set; }
	public decimal ValorTotalItensFiltrados { get; set; }

	public bool EhDoErp => Origem == DoErp;

	/// <summary>Chave dos itens: o numero do pedido ou o do carrinho.</summary>
	public string Codigo => (EhDoErp ? CodPedido : CodCarrinho) ?? string.Empty;

	/// <summary>Numero mostrado ao usuario.</summary>
	public string Numero => string.IsNullOrEmpty(CodCarrinho) ? CodPedido ?? string.Empty : CodCarrinho;

	public bool TemPedido => !string.IsNullOrWhiteSpace(CodPedido);

	public string ValorTotalItensTexto => FormatoCarrinho.Moeda(ValorTotalItens);
	public string ValorLiquidoTexto => FormatoCarrinho.Moeda(ValorTotalLiquido);

	/// <summary>Cancelado, liberado e parcial tem cor propria; a linha escolhida e sempre cinza.</summary>
	public Color CorLinha => Destacado ? CorDestaque : CodSituacaoPedido switch
	{
		"7" => Color.FromArgb("#FF0000"),
		"8" => Color.FromArgb("#00FF00"),
		"9" => Color.FromArgb("#FFFF00"),
		_ => Colors.White,
	};

	protected override void OnPropertyChanged(PropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.PropertyName == nameof(Destacado))
			base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(CorLinha)));
	}
}

/// <summary>Uma linha dos itens do pedido.</summary>
public partial class ItemPedido : ObservableObject
{
	public string CodItemPedido { get; set; } = string.Empty;
	public string CodProduto { get; set; } = string.Empty;
	public string? CodModelo { get; set; }
	public string? Descricao { get; set; }

	/// <summary>Produto que nao esta no cadastro do aparelho.</summary>
	public bool SemProduto { get; set; }

	public string? CodProdutoFoto { get; set; }
	public string? Fabrica { get; set; }
	public string? SituacaoItem { get; set; }
	public string? NotaFiscal { get; set; }
	public DateTime? DataEmissaoNF { get; set; }
	public int QtdCaixa { get; set; }
	public int QtdTotal { get; set; }
	public string? PercComissaoItem { get; set; }
	public string? MarkupCliente { get; set; }
	public string? MarkupAplicado { get; set; }
	public decimal ValorUnitario { get; set; }
	public decimal ValorUnitarioLiquido { get; set; }
	public decimal ValorTotal { get; set; }
	public decimal ValorTotalLiquido { get; set; }

	/// <summary>"CodDerivacao:Qtd|CodDerivacao:Qtd", so nos pedidos do ERP.</summary>
	public string? DistribuicaoGrade { get; set; }

	/// <summary>Percentuais separados por ponto e virgula.</summary>
	public string? Descontos { get; set; }

	[SQLite.Ignore]
	public string DescontoTexto { get; set; } = string.Empty;

	[SQLite.Ignore]
	public IReadOnlyList<GradeTamanho> Grade { get; set; } = [];

	public int? CaixasExibidas => QtdCaixa == 0 ? null : QtdCaixa;
	public int? TotalExibido => QtdTotal == 0 ? null : QtdTotal;
	public string ValorUnitarioTexto => FormatoCarrinho.Moeda(ValorUnitario);
	public string ValorUnitarioLiquidoTexto => FormatoCarrinho.Moeda(ValorUnitarioLiquido);
	public string ValorTotalTexto => FormatoCarrinho.Moeda(ValorTotal);
	public string ValorTotalLiquidoTexto => FormatoCarrinho.Moeda(ValorTotalLiquido);

	[ObservableProperty]
	private bool destacado;
}

/// <summary>Janela "Informacoes" do pedido.</summary>
public class InformacoesPedido
{
	public string? CondicaoPagamento { get; set; }
	public string? DiasBonificacao { get; set; }
	public string? Semana { get; set; }
	public string? Transportadora { get; set; }

	/// <summary>O PegadaMV tambem nao tem o redespacho.</summary>
	public string? Redespacho { get; set; }

	public string? Observacoes { get; set; }
	public bool FatParcial { get; set; }
	public bool FatAntecipado { get; set; }
	public string? DiasFatAntecipado { get; set; }
	public bool PrecoLiquido { get; set; }
}

/// <summary>O que a consulta de pedidos recebe.</summary>
public record ConsultaPedidos
{
	public DateTime? EmissaoInicial { get; init; }
	public DateTime? EmissaoFinal { get; init; }
	public DateTime? EntregaInicial { get; init; }
	public DateTime? EntregaFinal { get; init; }
	public DateTime? CadastroInicial { get; init; }
	public DateTime? CadastroFinal { get; init; }
	public string? OrdemCompra { get; init; }
	public string? NotaFiscal { get; init; }
	public string? Numero { get; init; }
	public string? Referencia { get; init; }
	public string? CodPessoaCliente { get; init; }
	public string? CodGrupoCliente { get; init; }
	public string? CodPessoaVendedor { get; init; }
	public IReadOnlyList<string> Situacoes { get; init; } = [];
	public IReadOnlyList<string> Tipos { get; init; } = [];

	/// <summary>Opcoes marcadas de cada nivel de produto.</summary>
	public IReadOnlyDictionary<string, IReadOnlyList<string>> Niveis { get; init; } = new Dictionary<string, IReadOnlyList<string>>();
}

/// <summary>Campos do pedido que so a planilha usa.</summary>
public class CabecalhoPlanilha
{
	public string? CodFabrica { get; set; }
	public string? CodTransportadora { get; set; }
	public string? CodRedespacho { get; set; }
	public string? CodSemana { get; set; }
	public string? DiasBonificacao { get; set; }
	public string? AceitaFaturamentoAntecipado { get; set; }
	public string? Observacoes { get; set; }
}

/// <summary>Descricoes dos codigos do pedido, para a planilha.</summary>
public class NomesPlanilha
{
	public string? CNPJ { get; set; }
	public string? RazaoSocial { get; set; }
	public string? NomeFantasia { get; set; }
	public string? Telefone { get; set; }
	public string? CondicaoPagamento { get; set; }
	public string? Representante { get; set; }
	public string? Preposto { get; set; }
	public string? TipoPedido { get; set; }
}

public class ProdutoPedidoPlanilha
{
	public string? Descricao { get; set; }
	public string? CodProdutoFoto { get; set; }
}

/// <summary>Item do pedido do ERP na impressao e na planilha.</summary>
public class ItemPedidoImpresso : ItemCarrinho
{
	public string? DistribuicaoGrade { get; set; }
}
