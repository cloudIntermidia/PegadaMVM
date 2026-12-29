namespace PegadaMVM.Models;

/// <summary>Um material da aba Comunicacao (TBT_MARKETING).</summary>
public class Marketing
{
	public string? Titulo { get; set; }
	public string? Descricao { get; set; }

	/// <summary>PDF, IMG, VID ou MOV.</summary>
	public string TipoArquivo { get; set; } = string.Empty;

	public string TipoMarketing { get; set; } = string.Empty;

	/// <summary>Nome na pasta de marketing: o codigo do material mais a extensao do tipo.</summary>
	public string NomeArquivo { get; set; } = string.Empty;
}

/// <summary>Materiais de um mesmo tipo, com o titulo dele na lista.</summary>
public class GrupoMarketing(string tipo, IEnumerable<Marketing> materiais) : List<Marketing>(materiais)
{
	public string Tipo { get; } = tipo;
}
