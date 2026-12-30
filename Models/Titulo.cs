using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Uma linha de Negocio > Titulos.</summary>
public partial class Titulo : ObservableObject
{
	private const string Pago = "2";
	private static readonly Color CorEscolhida = Color.FromArgb("#D9D9D9");

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CorLinha))]
	private bool destacado;

	public string? NumeroTitulo { get; set; }
	public string? Tipo { get; set; }
	public string? Cliente { get; set; }
	public string? CodSituacaoTitulo { get; set; }
	public string? Situacao { get; set; }
	public DateTime? DataEmissao { get; set; }
	public DateTime? DataVencimento { get; set; }
	public DateTime? DataPagamento { get; set; }
	public decimal ValorAberto { get; set; }
	public decimal ValorTotal { get; set; }
	public decimal ValorPago { get; set; }
	public string? NumeroNF { get; set; }
	public string? CodPortador { get; set; }

	/// <summary>Dias de hoje ate o vencimento; negativo quando vencido.</summary>
	private int? DiasAteVencer => (DataVencimento?.Date - DateTime.Today)?.Days;

	public bool Vencido => DiasAteVencer < 0;

	/// <summary>Sem sinal: o vencido aparece em vermelho. O titulo pago nao mostra os dias.</summary>
	public string DiasTexto => CodSituacaoTitulo == Pago || DiasAteVencer is not { } dias ? string.Empty : Math.Abs(dias).ToString(CultureInfo.InvariantCulture);

	public Color CorDias => Vencido ? Colors.Red : Colors.Black;
	public Color CorLinha => Destacado ? CorEscolhida : Colors.Transparent;
	public string ValorAbertoTexto => ValorAberto.ToString("N2", FormatoCarrinho.PtBr);
	public string ValorTotalTexto => ValorTotal.ToString("N2", FormatoCarrinho.PtBr);
}

/// <summary>Filtros da consulta de titulos. Codigo nulo nao filtra.</summary>
public record ConsultaTitulos
{
	public DateTime? EmissaoInicial { get; init; }
	public DateTime? EmissaoFinal { get; init; }
	public DateTime? VencimentoInicial { get; init; }
	public DateTime? VencimentoFinal { get; init; }
	public string? CodPessoaCliente { get; init; }
	public string? CodGrupoCliente { get; init; }
	public string? CodSituacao { get; init; }
	public string? TipoDocumento { get; init; }
	public string? CodPortador { get; init; }
	public string? NumeroTitulo { get; init; }
	public string? NotaFiscal { get; init; }
}

/// <summary>Rodape de Negocio > Titulos.</summary>
public record TotaisTitulos(decimal AVencer, decimal Vencido, decimal EmAberto, decimal Liquidado, decimal Total, int Quantidade)
{
	public static TotaisTitulos De(IReadOnlyCollection<Titulo> titulos)
	{
		var emAberto = titulos.Where(t => t.ValorAberto > 0).ToList();
		return new(
			emAberto.Where(t => !t.Vencido).Sum(t => t.ValorAberto),
			emAberto.Where(t => t.Vencido).Sum(t => t.ValorAberto),
			titulos.Sum(t => t.ValorAberto),
			titulos.Sum(t => t.ValorPago),
			titulos.Sum(t => t.ValorTotal),
			titulos.Count);
	}

	public string AVencerTexto => Texto(AVencer);
	public string VencidoTexto => Texto(Vencido);
	public string EmAbertoTexto => Texto(EmAberto);
	public string LiquidadoTexto => Texto(Liquidado);
	public string TotalTexto => Texto(Total);

	private static string Texto(decimal valor) => valor.ToString("N2", FormatoCarrinho.PtBr);
}
