using System.Globalization;

namespace PegadaMVM.Data.Queries;

/// <summary>Condicoes dos filtros preenchidos, com os valores.</summary>
public sealed class FiltrosSql
{
	private readonly List<string> _condicoes = [];

	public Dictionary<string, object?> Valores { get; } = [];
	public string Sql => string.Join("\n", _condicoes);

	public void Somar(string condicao, string nome, object? valor)
	{
		if (valor is null)
			return;
		_condicoes.Add($"AND {condicao}");
		Valores[nome] = valor;
	}

	/// <summary>Data no formato gravado no banco.</summary>
	public static string? Data(DateTime? data) => data?.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
}
