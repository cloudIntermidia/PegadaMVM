namespace PegadaMVM.Models;

/// <summary>Tudo que define uma consulta do Catalogo - BuscarModeloCommand do PegadaMV.</summary>
public class ConsultaCatalogo
{
	public const string SemTabela = "-1";

	/// <summary>Tabela do atendimento ou a padrao da marca; "-1" = nenhuma (valem as tabelas da pessoa).</summary>
	public string CodTabelaPreco { get; set; } = SemTabela;

	/// <summary>Nulo sem atendimento.</summary>
	public string? CodPessoaCliente { get; set; }

	public string? CodAtendimento { get; set; }

	/// <summary>Opcoes marcadas nos niveis, inclusive o Tipo Catalogo (nivel 9).</summary>
	public IReadOnlyList<NivelAtributo> Filtros { get; set; } = Array.Empty<NivelAtributo>();

	/// <summary>Trecho da descricao completa do produto ou do codigo do modelo.</summary>
	public string? Pesquisa { get; set; }

	/// <summary>Icone "possui preco" da tira branca: so produtos com preco na tabela.</summary>
	public bool SomenteComPreco { get; set; }

	public bool Favoritos { get; set; }
	public bool CampeaoVenda { get; set; }
	public bool Recomendacao { get; set; }
	public bool Novidade { get; set; }
	public bool Midia { get; set; }
	public bool MidiaAuxiliar { get; set; }
	public bool Promocional { get; set; }
	public bool SomenteVendaEstoque { get; set; }
	public bool EstoqueCaixa { get; set; }
	public bool EstoqueAvulso { get; set; }
	public bool EstoqueFuturo { get; set; }
}
