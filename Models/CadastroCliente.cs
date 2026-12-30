using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>O que foi digitado no cadastro de um cliente (TBT_CLIENTE e endereco principal).</summary>
public partial class CadastroCliente : ObservableObject
{
	public string? RazaoSocial { get; set; }
	public string? NomeFantasia { get; set; }
	public string? Cnpj { get; set; }
	public string? EmailNFE { get; set; }
	public string? Homepage { get; set; }
	public string? Suframa { get; set; }
	public DateTime? DataValidadeSuframa { get; set; }

	public string? Endereco { get; set; }
	public string? Numero { get; set; }
	public string? Complemento { get; set; }
	public string? Bairro { get; set; }
	public string? Cep { get; set; }
	public string? Telefone { get; set; }
	public string? Fax { get; set; }

	/// <summary>Fora do Brasil e sempre "EX"; quem identifica o estado e a descricao dele.</summary>
	public string? Uf { get; set; }
	public string? Cidade { get; set; }
	public string CodPais { get; set; } = "1";

	public string? CodigoBanco { get; set; }
	public string? NomeBanco { get; set; }
	public string? CodigoAgencia { get; set; }
	public string? DigitoAgencia { get; set; }
	public string? ContaCorrente { get; set; }
	public string? DigitoConta { get; set; }
	public string? NomeTitularConta { get; set; }
	public string? ChavePix { get; set; }

	public string? CodClienteCobranca { get; set; }
	public string? CodGrupoCliente { get; set; }
	public string? CodCondicaoPagamento { get; set; }
	public string? CodClasseRisco { get; set; }

	/// <summary>Representante ou preposto escolhido: vai como vendedor do cliente.</summary>
	public string? CodPessoaVendedor { get; set; }

	[ObservableProperty] private string? inscricaoEstadual;
	[ObservableProperty] private string? tipoChavePix;
	[ObservableProperty] private bool aceitaFaturamentoParcial = true;
	[ObservableProperty] private bool aceitaFaturamentoAntecipado;
	[ObservableProperty] private bool faturaContaOrdem;
}
