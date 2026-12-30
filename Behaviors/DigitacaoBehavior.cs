using System.Text.RegularExpressions;
using PegadaMVM.Services;

namespace PegadaMVM.Behaviors;

public enum TipoDigitacao
{
	/// <summary>Tudo em caixa alta.</summary>
	Maiusculas,

	/// <summary>Tudo em caixa baixa.</summary>
	Minusculas,

	/// <summary>99.999.999/9999-99, numerico ou alfanumerico.</summary>
	Cnpj,

	/// <summary>99999-999.</summary>
	Cep,

	/// <summary>(99) 999999999, so enquanto se digita no fim do campo.</summary>
	Telefone,

	/// <summary>Filtra so o trecho digitado: o valor gravado, como "2287-6000", fica como esta.</summary>
	SomenteNumeros,

	/// <summary>Letras sem acento, numeros e espaco.</summary>
	SemSimbolos,

	/// <summary>Nao altera o texto: fica vermelho enquanto o e-mail nao for valido.</summary>
	Email,
}

/// <summary>Mascaras e filtros dos campos de cadastro (Utils/Behaviors do PegadaMV).</summary>
public partial class DigitacaoBehavior : Behavior<InputView>
{
	private const string MascaraTelefone = "(99) 999999999";

	public TipoDigitacao Tipo { get; set; }

	[GeneratedRegex("[^0-9a-zA-Z ]+")]
	private static partial Regex Simbolos();

	[GeneratedRegex(@"^[0-9a-z]([-!#$%&'*+/=?^`{}|~\w]|\.(?!\.))*(?<=[0-9a-z])@([0-9a-z][-\w]*[0-9a-z]*\.)+[a-z0-9][-a-z0-9]{0,22}[a-z0-9]$|^[0-9a-z]@([0-9a-z][-\w]*[0-9a-z]*\.)+[a-z0-9][-a-z0-9]{0,22}[a-z0-9]$", RegexOptions.IgnoreCase)]
	private static partial Regex EmailValido();

	protected override void OnAttachedTo(InputView campo)
	{
		base.OnAttachedTo(campo);
		campo.TextChanged += AoMudarTexto;

		if (Tipo is TipoDigitacao.Maiusculas or TipoDigitacao.Cnpj)
			campo.Keyboard = Keyboard.Create(KeyboardFlags.CapitalizeCharacter);
	}

	protected override void OnDetachingFrom(InputView campo)
	{
		campo.TextChanged -= AoMudarTexto;
		base.OnDetachingFrom(campo);
	}

	private void AoMudarTexto(object? sender, TextChangedEventArgs e)
	{
		if (sender is not InputView campo || string.IsNullOrEmpty(e.NewTextValue))
			return;

		if (Tipo == TipoDigitacao.Email)
		{
			campo.TextColor = EmailValido().IsMatch(e.NewTextValue) ? Colors.Black : Colors.Red;
			return;
		}

		if (Tipo == TipoDigitacao.SomenteNumeros && !campo.IsFocused)
			return;

		var texto = Aplicar(e.OldTextValue ?? string.Empty, e.NewTextValue);
		if (texto != e.NewTextValue)
			campo.Text = texto;
	}

	private string Aplicar(string antigo, string novo) => Tipo switch
	{
		TipoDigitacao.Maiusculas => novo.ToUpperInvariant(),
		TipoDigitacao.Minusculas => novo.ToLowerInvariant(),
		TipoDigitacao.Cnpj => CnpjHelper.Mascarar(novo),
		TipoDigitacao.Cep => MascararCep(novo),
		TipoDigitacao.Telefone => MascararTelefone(antigo, novo),
		TipoDigitacao.SomenteNumeros => FiltrarInserido(antigo, novo),
		TipoDigitacao.SemSimbolos => Simbolos().Replace(novo, string.Empty),
		_ => novo,
	};

	private static string Digitos(string texto) => string.Concat(texto.Where(char.IsAsciiDigit));

	private static string FiltrarInserido(string antigo, string novo)
	{
		var menor = Math.Min(antigo.Length, novo.Length);
		var inicio = 0;
		while (inicio < menor && antigo[inicio] == novo[inicio])
			inicio++;

		var fim = 0;
		while (fim < menor - inicio && antigo[^(fim + 1)] == novo[^(fim + 1)])
			fim++;

		return novo[..inicio] + Digitos(novo[inicio..^fim]) + novo[^fim..];
	}

	private static string MascararCep(string texto)
	{
		var digitos = Digitos(texto);
		if (digitos.Length > 8)
			digitos = digitos[..8];
		return digitos.Length > 5 ? $"{digitos[..5]}-{digitos[5..]}" : digitos;
	}

	private static string MascararTelefone(string antigo, string novo)
	{
		if (novo.Length != antigo.Length + 1 || !novo.StartsWith(antigo, StringComparison.Ordinal))
			return novo;

		if (!char.IsAsciiDigit(novo[^1]) || antigo.Length >= MascaraTelefone.Length)
			return antigo;

		var valor = antigo;
		while (valor.Length < MascaraTelefone.Length && MascaraTelefone[valor.Length] != '9')
			valor += MascaraTelefone[valor.Length];
		return valor + novo[^1];
	}
}
