using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>
/// Filtros do Catalogo: a configuracao dos niveis (TBT_NIVEL) e as opcoes de cada um
/// (TBT_NIVEL_ATRIBUTO), traduzidas. Porte de NivelRepository.GetConfiguracaoNivel/GetNivel.
/// </summary>
public class NivelService
{
	private const string NivelColecao = "8";
	private const string NivelSegmento = "4";
	private const string NivelEstilo = "5";
	private const string NivelLinha = "6";
	private const string NivelCD = "7";

	/// <summary>Colecao, Tipo Catalogo, Cabedal, Forro e Solado mostram tambem opcoes sem produto, como no PegadaIOS.</summary>
	private static readonly string[] NiveisComTodasAsOpcoes = [NivelColecao, "9", "10", "11", "12"];

	/// <summary>Titulos fixos do app, que valem no lugar do cadastrado (CatalogoPageViewModel.LoadConfiguracaoNivel).</summary>
	private static readonly Dictionary<string, string> ChaveTitulo = new()
	{
		["1"] = "CatalogoFiltroGenero",
		["2"] = "CatalogoFiltroPublico",
		["7"] = "CatalogoFiltroFabrica",
		["8"] = "CatalogoFiltroColecao",
		["9"] = "CatalogoLblTipoCatalogo",
		["10"] = "CatalogoFiltroCabedal",
		["11"] = "CatalogoFiltroForro",
		["12"] = "CatalogoFiltroSolado",
	};

	/// <summary>Titulos que so mudam na Pronta Entrega; la a "fabrica" e o CD do estoque.</summary>
	private static readonly Dictionary<string, string> ChaveTituloPE = new()
	{
		[NivelSegmento] = "ProntaEntregaFiltroSegmento",
		[NivelEstilo] = "PdfPEEstilo",
		[NivelLinha] = "ProntaEntregaFiltroLinha",
		[NivelCD] = "ProntaEntregaFiltroCD",
	};

	private readonly DatabaseService _databaseService;

	public NivelService(DatabaseService databaseService)
	{
		_databaseService = databaseService;
	}

	/// <summary>Niveis do filtro na ordem configurada (TBT_NIVEL.Ordem).</summary>
	public Task<List<NivelConfig>> GetConfiguracaoNivelAsync(string? codMarca) => LerConfiguracaoAsync("NIV_CONFIGURACAO_GET", codMarca, ChaveTitulo);

	/// <summary>Niveis da Pronta Entrega (TBT_NIVEL.OrdemPE).</summary>
	public Task<List<NivelConfig>> GetConfiguracaoProntaEntregaAsync(string? codMarca) =>
		LerConfiguracaoAsync("NIV_CONFIGURACAO_PE_GET", codMarca, ChaveTitulo.Concat(ChaveTituloPE).GroupBy(t => t.Key).ToDictionary(g => g.Key, g => g.Last().Value));

	private async Task<List<NivelConfig>> LerConfiguracaoAsync(string consulta, string? codMarca, Dictionary<string, string> chaves)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql(consulta, "Query", new { CodIdioma = Traducao.Instancia.Idioma, CodMarca = codMarca });
		var niveis = await conexao.QueryAsync<NivelConfig>(sql, parametros);

		foreach (var nivel in niveis)
		{
			if (chaves.TryGetValue(nivel.CodNivel, out var chave))
				nivel.Titulo = Traducao.Instancia[chave];
		}

		return niveis;
	}

	/// <summary>Opcoes de um nivel. Com selecao nos niveis anteriores, so as que tem produto na combinacao.</summary>
	public Task<List<NivelAtributo>> GetNivelAsync(string codNivel, IEnumerable<NivelAtributo> selecionadosAnteriores)
	{
		var parametros = Parametros(codNivel);
		return LerOpcoesAsync(codNivel, parametros, coluna => Cascata(selecionadosAnteriores, coluna, parametros));
	}

	private static Dictionary<string, object?> Parametros(string codNivel) =>
		new() { ["CodNivel"] = codNivel, ["CodIdioma"] = Traducao.Instancia.Idioma };

	/// <summary>Um EXISTS por nivel anterior: o produto tem alguma das opcoes marcadas nele.</summary>
	private static string Cascata(IEnumerable<NivelAtributo> selecionados, string colunaProduto, Dictionary<string, object?> parametros) =>
		string.Concat(selecionados
			.GroupBy(f => f.CodNivel)
			.Select(nivel => $" AND EXISTS (SELECT 1 FROM TBT_NIVEL_PRODUTO NPC WHERE NPC.CodProduto = {colunaProduto} AND NPC.IndAtivo = 1"
				+ $" AND {FiltroNivelSql.Condicao(nivel.Key, nivel.Select(f => f.CodAtributo), parametros, "NPC")})"));

	/// <summary>
	/// Opcoes de um nivel da Pronta Entrega. Segmento, CD, Linha e Estilo listam o que tem estoque; os demais seguem a
	/// regra do Catalogo e, com algum nivel anterior selecionado, tambem exigem estoque.
	/// </summary>
	public async Task<List<NivelAtributo>> GetNivelProntaEntregaAsync(string codNivel, IEnumerable<NivelAtributo> selecionadosAnteriores, string codPessoaCD)
	{
		var anteriores = selecionadosAnteriores.ToList();
		var cds = anteriores.Where(f => f.CodNivel == NivelCD).Select(f => f.CodAtributo).ToList();
		var segmentos = anteriores.Where(f => f.CodNivel == NivelSegmento).ToList();
		var semCD = anteriores.Where(f => f.CodNivel != NivelCD).ToList();
		var parametros = Parametros(codNivel);

		string NoCD(string alias) => cds.Count == 0 ? string.Empty : $" AND {alias}.CodFabrica IN ({FiltroNivelSql.Lista(cds, parametros)})";

		switch (codNivel)
		{
			case NivelCD:
				parametros["CodPessoaCD"] = codPessoaCD;
				return await ConsultarAsync("NIV_PE_CD_GET", parametros, new()
				{
					["Filtro"] = segmentos.Count == 0
						? "F.CodFabrica IN (SELECT PCD.CodFabrica FROM TBT_PESSOA_CD PCD WHERE PCD.CodPessoa = @CodPessoaCD)"
							+ " AND EXISTS (SELECT 1 FROM TBT_ITEM_PRONTA_ENTREGA IPE WHERE IPE.CodFabrica = F.CodFabrica)"
						: "F.CodFabrica IN (SELECT IPE.CodFabrica FROM TBT_NIVEL_PRODUTO NPS CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodProduto = NPS.CodProduto"
							+ $" WHERE NPS.IndAtivo = 1 AND {FiltroNivelSql.Condicao(NivelSegmento, segmentos.Select(s => s.CodAtributo), parametros, "NPS")})",
				});

			case NivelSegmento:
				return await ConsultarAsync("NIV_PE_ATRIBUTOS_GET", parametros, new() { ["Estoque"] = string.Empty, ["Cascata"] = string.Empty });

			case NivelLinha:
				return await ConsultarAsync("NIV_PE_ATRIBUTOS_GET", parametros, new()
				{
					["Estoque"] = "AND IPE.Quantidade > 0" + NoCD("IPE"),
					["Cascata"] = Cascata(segmentos, "PLA.CodProduto", parametros),
				});

			case NivelEstilo:
				return await ConsultarAsync("NIV_PE_ATRIBUTOS_GET", parametros, new()
				{
					["Estoque"] = NoCD("IPE"),
					["Cascata"] = Cascata(semCD, "PLA.CodProduto", parametros),
				});

			default:
				return await LerOpcoesAsync(codNivel, parametros, coluna => anteriores.Count == 0
					? string.Empty
					: $" AND EXISTS (SELECT 1 FROM TBT_ITEM_PRONTA_ENTREGA IPEC WHERE IPEC.CodProduto = {coluna}{NoCD("IPEC")})" + Cascata(semCD, coluna, parametros));
		}
	}

	private async Task<List<NivelAtributo>> LerOpcoesAsync(string codNivel, Dictionary<string, object?> parametros, Func<string, string> montarCascata)
	{
		var idioma = Traducao.Instancia.Idioma;
		var todasAsOpcoes = NiveisComTodasAsOpcoes.Contains(codNivel);
		var colunaProduto = todasAsOpcoes ? "PLC.CodProduto" : "P.CodProduto";

		var cascata = montarCascata(colunaProduto);

		if (todasAsOpcoes && cascata.Length > 0)
		{
			cascata = "AND EXISTS (SELECT 1 FROM TBT_NIVEL_PRODUTO PLC INNER JOIN TBT_PRODUTO PC ON PC.CodProduto = PLC.CodProduto"
				+ $" WHERE PLC.CodNivel = PNA.CodNivel AND PLC.CodAtributo = PNA.CodAtributo AND PLC.IndAtivo = 1{cascata})";
		}

		var fragmentos = new Dictionary<string, string>
		{
			["Cascata"] = cascata,
			["Ordem"] = codNivel != NivelColecao ? "PNA.Descricao"
				: idioma == Traducao.IdiomaPadrao ? "CAST(PNA.CodAtributo AS INTEGER) DESC"
				: "CAST(IFNULL(NI.Descricao, PNA.Descricao) AS INTEGER) DESC",
		};

		return await ConsultarAsync(todasAsOpcoes ? "NIV_ATRIBUTOS_TODOS_GET" : "NIV_ATRIBUTOS_GET", parametros, fragmentos);
	}

	private async Task<List<NivelAtributo>> ConsultarAsync(string consulta, Dictionary<string, object?> parametros, Dictionary<string, string> fragmentos)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql(consulta, "Query", parametros, fragmentos);
		return await conexao.QueryAsync<NivelAtributo>(sql, valores);
	}
}
