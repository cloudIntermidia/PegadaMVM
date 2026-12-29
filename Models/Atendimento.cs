namespace PegadaMVM.Models;

/// <summary>Um atendimento do usuario (AtendimentoCommandResult do PegadaMV).</summary>
public class Atendimento
{
	public const string TipoGrupo = "G";

	public string CodAtendimento { get; set; } = string.Empty;

	/// <summary>"codigo - razao social" do cliente, ou o nome do grupo.</summary>
	public string Descricao { get; set; } = string.Empty;

	public int IndAberto { get; set; }

	public string? TipoClienteAtendimento { get; set; }

	public string? CodTabelaPreco { get; set; }

	/// <summary>No atendimento de grupo, o primeiro cliente.</summary>
	public string? CodPessoaCliente { get; set; }

	public bool EhGrupo => TipoClienteAtendimento == TipoGrupo;
}
