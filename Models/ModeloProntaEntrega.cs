using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Uma linha da lista da Pronta Entrega: produto, CD e disponibilidade.</summary>
public partial class ModeloProntaEntrega : ObservableObject
{
	public const string Avulso = "AVULSO";
	public const string Disponivel = "DISPONIVEL";

	public string? Segmento { get; set; }
	public string? DescricaoFabrica { get; set; }
	public string? Linha { get; set; }
	public string? CodModelo { get; set; }
	public bool ItemEPromocao { get; set; }
	public bool IndNovidade { get; set; }
	public bool IndMidia { get; set; }
	public string CodProduto { get; set; } = string.Empty;
	public string? DescricaoCompleta { get; set; }

	/// <summary>"AVULSO", "DISPONIVEL" ou a data do lote futuro (dd/MM/yyyy).</summary>
	public string DataDisponibilidade { get; set; } = Disponivel;

	[ObservableProperty]
	private int pares;

	public string CodFabrica { get; set; } = string.Empty;
	public string? CodProdutoFoto { get; set; }
	public string? CodLinha { get; set; }

	public decimal? PrecoVenda { get; set; }
	public decimal PrecoOriginal { get; set; }
	public decimal? PrecoPVL { get; set; }
	public decimal Desconto { get; set; }
	public string? Moeda { get; set; }

	public bool ExibeEstoqueAvulso { get; set; }
	public bool IndEstoqueFuturo { get; set; }

	[ObservableProperty]
	private bool favorito;

	[ObservableProperty]
	private bool selecionado;

	public bool EhAvulso => DataDisponibilidade == Avulso;
}

/// <summary>Estoque do produto no CD da linha selecionada.</summary>
public class ResumoProntaEntrega
{
	public decimal Caixa { get; set; }
	public decimal Futuro { get; set; }
	public decimal Avulso { get; set; }
}
