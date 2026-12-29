using System.Globalization;
using System.Text.RegularExpressions;

namespace PegadaMVM.Models;

/// <summary>
/// Popup "Informacoes" do cliente. As propriedades com sufixo Texto seguem a formatacao do
/// InformacaoClienteViewController (PegadaIOS), inclusive os cortes de telefone e CEP.
/// </summary>
public class InfoCliente
{
	public string? CodPessoaCliente { get; set; }
	public string? RazaoSocial { get; set; }
	public string? NomeFantasia { get; set; }
	public string? CNPJ { get; set; }
	public string? CodSituacaoCliente { get; set; }
	public string? Contato { get; set; }
	public string? Telefone1 { get; set; }
	public string? Telefone2 { get; set; }
	public string? Email { get; set; }
	public string? EmailNFE { get; set; }
	public string? InscricaoEstadual { get; set; }
	public string? UsaClasseRisco { get; set; }
	public string? CreditoLiberado { get; set; }
	public string? DescricaoClasseRisco { get; set; }
	public string? LimiteCredito { get; set; }
	public string? LimiteCreditoGrupo { get; set; }
	public string? LimiteTotal { get; set; }
	public string? LimiteFaturamento { get; set; }
	public string? UltimaAtualizacao { get; set; }
	public string? Rede { get; set; }
	public string? Representante { get; set; }
	public string? Endereco { get; set; }
	public string? Complemento { get; set; }
	public string? Bairro { get; set; }
	public string? Cidade { get; set; }
	public string? UF { get; set; }
	public string? CEP { get; set; }

	/// <summary>So formata CNPJ de 14 posicoes; o resto fica em branco.</summary>
	public string CnpjTexto => CNPJ is { Length: 14 } c ? $"{c[..2]}.{c[2..5]}.{c[5..8]}/{c[8..12]}-{c[12..]}" : string.Empty;

	public string Telefone1Texto => FormatarTelefone(Telefone1);
	public string Telefone2Texto => FormatarTelefone(Telefone2);
	public string CepTexto => FormatarCep(CEP);

	/// <summary>Sem valor conta como "Sim".</summary>
	public string CreditoLiberadoTexto => (CreditoLiberado ?? "1") == "1" ? "Sim" : "Não";
	public string UsaClasseRiscoTexto => (UsaClasseRisco ?? "1") == "1" ? "Sim" : "Não";

	public string SituacaoTexto => (CodSituacaoCliente ?? "0") switch
	{
		"0" => "Liberado",
		"1" => "Bloqueado",
		"50" => "Em digitação",
		"51" => "Enviado",
		_ => string.Empty,
	};

	public string LimiteCreditoTexto => FormatarLimite(LimiteCredito);
	public string LimiteCreditoGrupoTexto => FormatarLimite(LimiteCreditoGrupo);
	public string LimiteTotalTexto => FormatarLimite(LimiteTotal);
	public string LimiteFaturamentoTexto => FormatarLimite(LimiteFaturamento);

	private static string FormatarLimite(string? valor)
	{
		// O banco devolve parte dos limites como numero real ("1300000.0").
		var inteiro = valor?.EndsWith(".0", StringComparison.Ordinal) == true ? valor[..^2] : valor;
		return $"R${inteiro ?? "0"},00";
	}

	private static string FormatarCep(string? cep)
	{
		var prefixo = Regex.Match(cep?.Trim() ?? string.Empty, @"^[+-]?\d+(\.\d+)?");
		if (!prefixo.Success || !decimal.TryParse(prefixo.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var numero))
			return string.Empty;

		var s = ((long)numero).ToString(CultureInfo.InvariantCulture);
		return s.Length switch
		{
			>= 8 => $"{s[..2]}.{s[2..5]}-{s[5..8]}",
			7 => $"{s[..1]}.{s[1..4]}-{s[4..]}",
			_ => string.Empty,
		};
	}

	private static string FormatarTelefone(string? tel)
	{
		switch (tel?.Length)
		{
			case null:
				return string.Empty;
			case 11:
				return $"({tel[..2]}) {tel[3..8]}-{tel[8..]}";
			case 12:
				return $"({tel[..2]}) {tel[3..8]}-{tel[8..]}";
			case 9 when tel.Replace(" ", "") is { Length: >= 8 } fone:
				return $"{fone[..4]}-{fone[4..8]}";
			default:
				return tel;
		}
	}
}
