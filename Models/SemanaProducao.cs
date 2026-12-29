namespace PegadaMVM.Models;

/// <summary>Semana de producao de uma fabrica (TBT_FABRICA_SEMANAS).</summary>
public class SemanaProducao
{
	public string CodSemana { get; set; } = string.Empty;

	public string CodFabrica { get; set; } = string.Empty;

	public DateTime DataInicial { get; set; }

	public DateTime DataFinal { get; set; }

	public string Descricao => $"{DataInicial:dd/MM/yyyy} a {DataFinal:dd/MM/yyyy}";
}
