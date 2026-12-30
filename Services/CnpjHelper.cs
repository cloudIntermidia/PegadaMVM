namespace PegadaMVM.Services;

/// <summary>
/// CNPJ numerico e alfanumerico (CnpjHelper do PegadaMV): as 12 primeiras posicoes aceitam A-Z e 0-9, os
/// 2 digitos verificadores sao sempre numericos.
/// </summary>
public static class CnpjHelper
{
	private const int Tamanho = 14;
	private static readonly int[] Pesos1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
	private static readonly int[] Pesos2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

	public static string Limpar(string? cnpj) =>
		string.Concat((cnpj ?? string.Empty).ToUpperInvariant().Where(char.IsAsciiLetterOrDigit));

	/// <summary>Mascara 99.999.999/9999-99 durante a digitacao: letras so nas 12 primeiras posicoes.</summary>
	public static string Mascarar(string? texto)
	{
		var mascarado = new System.Text.StringBuilder(18);
		var posicao = 0;
		foreach (var c in Limpar(texto))
		{
			if (posicao == Tamanho)
				break;
			if (posicao >= 12 && !char.IsAsciiDigit(c))
				continue;

			mascarado.Append(posicao switch { 2 or 5 => ".", 8 => "/", 12 => "-", _ => string.Empty }).Append(c);
			posicao++;
		}

		return mascarado.ToString();
	}

	/// <summary>CNPJ ou CPF com a mascara; outro tamanho sai como veio.</summary>
	public static string Formatar(string? documento)
	{
		if (string.IsNullOrWhiteSpace(documento))
			return string.Empty;
		if (Limpar(documento).Length == Tamanho)
			return Mascarar(documento);

		var digitos = string.Concat(documento.Where(char.IsAsciiDigit));
		return digitos.Length == 11 ? $"{digitos[..3]}.{digitos[3..6]}.{digitos[6..9]}-{digitos[9..]}" : documento;
	}

	public static bool Validar(string? cnpj)
	{
		var limpo = Limpar(cnpj);

		// O CNPJ zerado passa no modulo 11, mas nao e valido.
		if (limpo.Length != Tamanho || !char.IsAsciiDigit(limpo[12]) || !char.IsAsciiDigit(limpo[13]) || limpo.All(c => c == '0'))
			return false;

		return Digito(limpo, Pesos1) == limpo[12] - '0' && Digito(limpo, Pesos2) == limpo[13] - '0';
	}

	/// <summary>Valor do caractere no calculo: codigo ASCII menos 48 ('A' = 17).</summary>
	private static int Digito(string cnpj, int[] pesos)
	{
		var resto = pesos.Select((peso, i) => (cnpj[i] - '0') * peso).Sum() % 11;
		return resto < 2 ? 0 : 11 - resto;
	}
}
