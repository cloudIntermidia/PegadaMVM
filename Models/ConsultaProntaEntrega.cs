namespace PegadaMVM.Models;

public enum TipoEstoquePE { Disponivel, Futuro, Avulso }

public enum OrdemPE { Padrao, ProdutoCrescente, ProdutoDecrescente, ParesCrescente, ParesDecrescente }

/// <summary>Tudo que define uma consulta da Pronta Entrega.</summary>
public class ConsultaProntaEntrega
{
	/// <summary>Nulo sem atendimento: valem as tabelas do representante.</summary>
	public string? CodAtendimento { get; set; }

	public string? CodTabelaPreco { get; set; }

	public IReadOnlyList<NivelAtributo> Filtros { get; set; } = [];

	/// <summary>Trecho da descricao completa do produto ou do codigo do modelo.</summary>
	public string? Pesquisa { get; set; }

	public bool Promocional { get; set; }
	public bool Favoritos { get; set; }
	public bool CampeaoVenda { get; set; }
	public bool Recomendacao { get; set; }
	public bool Novidade { get; set; }
	public bool Midia { get; set; }
	public bool MidiaAuxiliar { get; set; }
	public bool EstoqueFuturo { get; set; }
	public bool EstoqueCaixa { get; set; }
	public bool EstoqueAvulso { get; set; }

	public DateTime? InicioEstoqueFuturo { get; set; }
	public DateTime? FimEstoqueFuturo { get; set; }

	public OrdemPE Ordem { get; set; }
}
