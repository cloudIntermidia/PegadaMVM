namespace PegadaMVM.ViewModels;

/// <summary>Tela aberta por cima do Catalogo que se refaz quando o atendimento em uso muda (AtendimentoFoiAlterado do PegadaMV).</summary>
public interface IAcompanhaAtendimento
{
	Task AoAlterarAtendimentoAsync();
}
