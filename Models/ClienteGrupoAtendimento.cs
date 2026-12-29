using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Cliente do atendimento de grupo: os marcados recebem o item, cada um no seu carrinho.</summary>
public partial class ClienteGrupoAtendimento : ObservableObject
{
	public string CodPessoaCliente { get; set; } = string.Empty;

	public string? RazaoSocial { get; set; }

	public string? CNPJ { get; set; }

	public string? Cidade { get; set; }

	public string? Telefone1 { get; set; }

	public string? Endereco { get; set; }

	public string? DescricaoGrupo { get; set; }

	/// <summary>Bloqueado para venda aparece em vermelho e nao recebe o item.</summary>
	public bool PermitePedido { get; set; }

	[ObservableProperty]
	private bool marcado;

	public string Informacoes => string.Join(" ", new[] { CnpjFormatado, Cidade, Telefone1, Endereco }.Where(p => !string.IsNullOrWhiteSpace(p)));

	private string? CnpjFormatado => CNPJ is { Length: 14 } c ? $"{c[..2]}.{c[2..5]}.{c[5..8]}/{c[8..12]}-{c[12..]}" : CNPJ;
}
