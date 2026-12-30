using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Um cliente das listas do Novo Atendimento (ClienteCommandResult do PegadaMV).</summary>
public partial class Cliente : ObservableObject
{
	public string CodPessoaCliente { get; set; } = string.Empty;

	public string RazaoSocial { get; set; } = string.Empty;

	public string? NomeFantasia { get; set; }

	public string? CNPJ { get; set; }

	public string? Cidade { get; set; }

	public string? UF { get; set; }

	public string? EnderecoPrincipalCompleto { get; set; }

	public bool IndAtivo { get; set; }

	/// <summary>TBT_SITUACAO_CLIENTE.IDExterno: 1 = situacao que permite pedido.</summary>
	public int IdExternoSituacao { get; set; }

	public bool CreditoLiberado { get; set; }

	public bool UsaClasseRisco { get; set; }

	/// <summary>Permissao da classe de risco do cliente; so vale quando UsaClasseRisco.</summary>
	public bool PermiteDigitacao { get; set; }

	public bool PermiteAjustePreco { get; set; }

	public decimal Markup { get; set; }

	/// <summary>Grupo do cliente.</summary>
	public string? RedeCliente { get; set; }

	public bool TemNomeFantasia => !string.IsNullOrWhiteSpace(NomeFantasia);

	public string Apelido => $"{RazaoSocial} - {CNPJ}";

	public string Localidade => $"{Cidade} - {UF}";

	/// <summary>Cliente bloqueado aparece em vermelho e nao abre atendimento.</summary>
	public bool Liberado => IndAtivo && IdExternoSituacao == 1 && CreditoLiberado && (!UsaClasseRisco || PermiteDigitacao);

	/// <summary>Linha escolhida para o atendimento.</summary>
	[ObservableProperty]
	private bool selecionado;

	/// <summary>Marcado para a atualizacao de situacao comercial.</summary>
	[ObservableProperty]
	private bool marcado;
}
