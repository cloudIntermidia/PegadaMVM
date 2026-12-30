using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Um contato do cliente (TBT_CONTATO).</summary>
public partial class ContatoCliente : ObservableObject
{
	public string CodPessoaCliente { get; set; } = string.Empty;

	/// <summary>0 enquanto o contato nao foi gravado.</summary>
	public int SeqContato { get; set; }
	public string? Nome { get; set; }
	public string? Cargo { get; set; }
	public string? Email { get; set; }
	public DateTime DataNascimento { get; set; }
	public string DataNascimentoTexto => DataNascimento > DateTime.MinValue ? DataNascimento.ToString("dd/MM/yyyy") : string.Empty;
	public string Telefone { get; set; } = string.Empty;
	public bool CopiaBoleto { get; set; }
	public bool CopiaPedido { get; set; }
	public bool AlertaPagamento { get; set; }
	public bool AlertaVencimento { get; set; }
	public bool RecebeMarketing { get; set; }
	public bool Excluido { get; set; }

	/// <summary>Linha marcada em Negocio > Clientes.</summary>
	[ObservableProperty] private bool selecionado;

	public bool TelefonePendente => string.IsNullOrEmpty(Telefone);

	/// <summary>Quem fecha pedido precisa de um contato que receba a copia do boleto ou do pedido.</summary>
	public bool CopiaPendente => !CopiaBoleto && !CopiaPedido;

	/// <summary>Fixo em portugues, como no PegadaMV.</summary>
	public string Status => Excluido ? "Inativo" : "Ativo";

	/// <summary>Formatado pelo tamanho gravado; os telefones do ERP vem com separadores variados.</summary>
	public string TelefoneTexto => Telefone switch
	{
		{ Length: 10 } t => $"({t[..2]}) {t[2..6]}-{t[6..]}",
		{ Length: 11 } t => $"({t[..2]}) {t[2..7]}-{t[7..]}",
		{ Length: 12 } t => $"({t[..2]}) {t[3..8]}-{t[8..]}",
		{ Length: 13 } t => $"({t[2..4]}) {t[4..9]}-{t[9..]}",
		{ Length: 9 } t when t.Replace(" ", "") is { Length: >= 8 } n => $"{n[..4]}-{n[4..8]}",
		_ => Telefone,
	};
}
