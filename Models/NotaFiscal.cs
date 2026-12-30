using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Uma linha de Negocio > Notas.</summary>
public partial class NotaFiscal : ObservableObject
{
	private static readonly Color CorEscolhida = Color.FromArgb("#D9D9D9");

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CorLinha))]
	private bool destacado;

	public DateTime? DataEmissao { get; set; }
	public string? CodEmpresa { get; set; }
	public string? NumeroNF { get; set; }
	public string? SerieNF { get; set; }
	public string? CodFilial { get; set; }
	public string? Cliente { get; set; }
	public string? CNPJ { get; set; }
	public string? Situacao { get; set; }
	public int QtdTotal { get; set; }
	public decimal ValorTotal { get; set; }

	public Color CorLinha => Destacado ? CorEscolhida : Colors.Transparent;
	public string ValorTotalTexto => ValorTotal.ToString("N2", FormatoCarrinho.PtBr);
}

/// <summary>Filtros da consulta de notas. Codigo nulo nao filtra.</summary>
public record ConsultaNotas
{
	public DateTime? EmissaoInicial { get; init; }
	public DateTime? EmissaoFinal { get; init; }
	public string? CodPessoaVendedor { get; init; }
	public string? CodPessoaCliente { get; init; }
	public string? CodGrupoCliente { get; init; }
	public string? CodSituacao { get; init; }
	public string? NumeroPedido { get; init; }
	public string? NumeroNota { get; init; }
}

/// <summary>Rodape de Negocio > Notas.</summary>
public record TotaisNotas(int Quantidade, decimal Valor, int Notas)
{
	public static readonly TotaisNotas Vazio = new(0, 0, 0);

	public static TotaisNotas De(IReadOnlyCollection<NotaFiscal> notas) => new(notas.Sum(n => n.QtdTotal), notas.Sum(n => n.ValorTotal), notas.Count);

	public string ValorTexto => Valor.ToString("N2", FormatoCarrinho.PtBr);
}

/// <summary>Dados do PDF das notas listadas.</summary>
public record ImpressaoNotas(IReadOnlyList<NotaFiscal> Notas, bool FiltrouCliente, string NomeUsuario, string Versao, byte[]? Logo);
