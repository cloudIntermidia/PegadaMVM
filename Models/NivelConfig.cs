namespace PegadaMVM.Models;

/// <summary>
/// Uma linha de TBT_NIVEL - a configuracao de um dos niveis de filtro do Catalogo
/// (Genero/Publico/Grupo Segmento/Segmento/Estilo/Linha, etc). Mesma fonte que o
/// CatalogoPageViewModel.ConfigNiveis do app Xamarin de referencia (carregada via
/// PRO_CONFIGURACAO_NIVEL_GET - ver NivelService.GetConfiguracaoNivelAsync).
/// </summary>
public class NivelConfig
{
	public string CodNivel { get; set; } = string.Empty;
	public int? Ordem { get; set; }
	public string Titulo { get; set; } = string.Empty;
	public string? Descricao { get; set; }
	public string? FiltroCatalogo { get; set; }
	public string? QuebraPedido { get; set; }
	public string? ValidaMultiplos { get; set; }
	public string? ExibirNoDetalhe { get; set; }
	public string? PermiteSelecaoMultipla { get; set; }
	public string? SegmentaCliente { get; set; }
	public string? RecarregaCatalogo { get; set; }

	/// <summary>Flags de TBT_NIVEL vem como '0'/'1' (texto), igual ao app de referencia - aqui so exposto como bool pronto pra usar.</summary>
	public bool PermiteMultiplo => PermiteSelecaoMultipla == "1";

	/// <summary>Quando '1', selecionar um valor deste nivel fecha o popup e refaz a busca na hora (ver CatalogoViewModel.SelecionarItemNivelAsync).</summary>
	public bool Recarrega => RecarregaCatalogo == "1";
}
