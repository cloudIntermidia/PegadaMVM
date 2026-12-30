namespace PegadaMVM.Models;

/// <summary>Um cliente como aparece em Negocio > Clientes (CadastroClientePageViewModel do PegadaMV).</summary>
public class FichaCliente
{
	public string CodPessoaCliente { get; set; } = string.Empty;
	public string? RazaoSocial { get; set; }
	public string? NomeFantasia { get; set; }
	public string? CNPJ { get; set; }
	public string? CodSituacaoCliente { get; set; }
	public string? CodGrupoCliente { get; set; }
	public string? Telefone1 { get; set; }
	public string? Email { get; set; }
	public string? EmailNFE { get; set; }
	public string? InscricaoEstadual { get; set; }
	public decimal LimiteCredito { get; set; }
	public decimal LimiteTotal { get; set; }
	public decimal LimiteCreditoGrupo { get; set; }
	public decimal LimiteFaturamento { get; set; }
	public string? CodClasseRisco { get; set; }
	public string? ClasseRisco { get; set; }
	public string? CodCondicaoPagamento { get; set; }
	public string? CondicaoPagamento { get; set; }
	public string? Rede { get; set; }
	public string? Suframa { get; set; }
	public DateTime? DataValidadeSuframa { get; set; }
	public string? Homepage { get; set; }
	public string? CodigoBanco { get; set; }
	public string? NomeBanco { get; set; }
	public string? CodigoAgencia { get; set; }
	public string? DigitoAgencia { get; set; }
	public string? ContaCorrente { get; set; }
	public string? DigitoConta { get; set; }
	public string? NomeTitularConta { get; set; }
	public string? TipoChavePix { get; set; }
	public string? ChavePix { get; set; }
	public string? CodClienteEntrega { get; set; }
	public string? CodClienteCobranca { get; set; }
	public string? CodPais { get; set; }
	public string? Pais { get; set; }
	public string? Representante { get; set; }
	public string? CodPessoaVendedor { get; set; }
	public bool FaturaContaOrdem { get; set; }
	public bool FaturamentoParcial { get; set; }
	public bool FaturamentoAntecipado { get; set; }
	public bool PrecoLiquido { get; set; }
	public bool Ativo { get; set; }
	public bool PermiteDigitacao { get; set; }
	public bool CreditoLiberado { get; set; }

	/// <summary>So o cliente da carteira do usuario pode ser editado.</summary>
	public bool NaCarteira { get; set; }

	public EnderecoFicha? Principal { get; set; }
	public EnderecoFicha? Cobranca { get; set; }

	/// <summary>Endereco principal do cliente indicado para a entrega.</summary>
	public EnderecoFicha? Entrega { get; set; }

	public string CnpjTexto => Services.CnpjHelper.Formatar(CNPJ);

	/// <summary>O cadastro feito no app grava so EmailNFE.</summary>
	public string? EmailTexto => string.IsNullOrWhiteSpace(EmailNFE) ? Email : EmailNFE;

	/// <summary>O servidor ainda nao envia Telefone1.</summary>
	public string? TelefoneTexto => string.IsNullOrWhiteSpace(Telefone1) ? Principal?.Telefone : Telefone1;

	public string AgenciaTexto => JuntarDigito(CodigoAgencia, DigitoAgencia);
	public string ContaTexto => JuntarDigito(ContaCorrente, DigitoConta);

	public string LimiteCreditoTexto => Reais(LimiteCredito);
	public string LimiteTotalTexto => Reais(LimiteTotal);
	public string LimiteCreditoGrupoTexto => Reais(LimiteCreditoGrupo);
	public string LimiteFaturamentoTexto => Reais(LimiteFaturamento);

	/// <summary>Chave de traducao; vazia numa situacao desconhecida.</summary>
	public string ChaveSituacao => CodSituacaoCliente switch
	{
		"0" => "PegCadClienteSitLiberado",
		"1" or "51" => "PegCadClienteSitBloqueado",
		"50" => "PegCadClienteSitEmDigitacao",
		_ => string.Empty,
	};

	public string Situacao => ChaveSituacao.Length == 0 ? string.Empty : Idiomas.Traducao.Instancia[ChaveSituacao];

	private static string JuntarDigito(string? valor, string? digito) => string.Join(" - ", new[] { valor, digito }.Where(x => !string.IsNullOrWhiteSpace(x)));

	private static string Reais(decimal valor) => $"R${valor:0},00";
}

/// <summary>Um endereco do cliente (TBT_ENDERECO_CLIENTE).</summary>
public class EnderecoFicha
{
	public string? Endereco { get; set; }
	public string? Numero { get; set; }
	public string? Complemento { get; set; }
	public string? Bairro { get; set; }
	public string? Cidade { get; set; }
	public string? UF { get; set; }
	public string? CEP { get; set; }
	public string? Telefone { get; set; }
	public string? Fax { get; set; }

	public string EnderecoComNumero => $"{Endereco}, {Numero}";

	/// <summary>99999-999.</summary>
	public string? CepTexto
	{
		get
		{
			var cep = CEP?.Replace("-", "");
			return cep is { Length: > 5 } ? $"{cep[..5]}-{cep[5..]}" : cep;
		}
	}

	/// <summary>99.999-999; com 7 digitos ganha o zero que o ERP perde, e com menos fica vazio.</summary>
	public string CepPontuado
	{
		get
		{
			var digitos = string.Concat((CEP ?? string.Empty).Where(char.IsAsciiDigit));
			if (digitos.Length == 7)
				digitos = "0" + digitos;
			return digitos.Length > 7 ? $"{digitos[..2]}.{digitos[2..5]}-{digitos[5..8]}" : string.Empty;
		}
	}
}
