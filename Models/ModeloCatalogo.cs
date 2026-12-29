using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Controls;
using PegadaMVM.Idiomas;

namespace PegadaMVM.Models;

/// <summary>
/// Um card do grid de Catalogo - equivalente simplificado do ModeloCommandResult do app
/// Xamarin de referencia (MobiliVendas.Core.Domain/Commands/Results/ModeloCommandResult.cs,
/// que tem mais de 100 propriedades). So os campos que o card (CatalogoTemplate) realmente
/// usa entram aqui - o resto (preco, estoque, promocao, etc) vem de CatalogoService.
///
/// MostraSigla/MostraQtdEstoque sao [ObservableProperty] (nao so "set;" comum) porque os
/// toggles da tira branca (OcultaSigla/OcultaQtdEstoque no CatalogoViewModel) atualizam esses
/// dois campos nos itens JA carregados em tela, sem refazer a consulta - sem notificar a
/// mudanca o CollectionView nao redesenha os cards ja visiveis.
/// </summary>
public partial class ModeloCatalogo : ObservableObject
{
	public string CodModelo { get; set; } = string.Empty;

	/// <summary>UPPER(M.Descricao) no app de referencia - modelos de calcado sao nomeados por codigo numerico, nao por nome (ex: "131221").</summary>
	public string Descricao { get; set; } = string.Empty;

	/// <summary>
	/// Nas Combinacoes, o produto/cor do card. Na grade de modelos, a cor que representa o modelo e
	/// abre primeiro nas Combinacoes.
	/// </summary>
	public string CodProduto { get; set; } = string.Empty;

	/// <summary>Chave em TBT_FOTO_PRODUTO.CodProdutoFoto (a foto e do MODELO, nao do produto/cor especifico - mesmo agrupamento do app de referencia). A imagem em si nao vem nessa consulta - ver ImagemFoto.</summary>
	public string? CodProdutoFoto { get; set; }

	/// <summary>
	/// Carregada sob demanda (nao faz parte da consulta principal) quando o card entra na
	/// tela - ver CatalogoView.xaml.cs. Ficar de fora do SELECT principal evita puxar a foto
	/// em base64/BLOB de centenas de modelos de uma vez so pra mostrar os ~20 que cabem na
	/// tela; nula ate carregar, o placeholder estatico fica visivel embaixo dela.
	/// </summary>
	[ObservableProperty]
	private ImageSource? imagemFoto;

	public decimal? PrecoPor { get; set; }

	public decimal? PrecoDe { get; set; }

	/// <summary>Moeda da tabela de onde veio o preco (TBT_TABELA_PRECO.Moeda).</summary>
	public string? Moeda { get; set; }

	/// <summary>Tabela que deu o preco; vazia = produto fora da tabela (sem PVL no card).</summary>
	public string? CodTabelaPreco { get; set; }

	/// <summary>Cifrao da tira branca ligado e atendimento aberto.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ExibePrecoDe))]
	private bool mostraPreco;

	/// <summary>O "De" riscado exige preco original; sem ele o rotulo ficaria sozinho.</summary>
	public bool ExibePrecoDe => MostraPreco && IndPromocional && PrecoDe > 0;

	public string PrecoDeTexto => $"{Traducao.Instancia["CatalogoCelulaPrecoDe"]} {FormatarPreco(PrecoDe, Moeda)}";

	public string PrecoPorTexto => IndPromocional
		? $"{Traducao.Instancia["CatalogoCelulaPrecoPor"]} {FormatarPreco(PrecoPor, Moeda)}"
		: FormatarPreco(PrecoPor, Moeda);

	public string PrecoPVLTexto => string.IsNullOrEmpty(CodTabelaPreco)
		? string.Empty
		: $"{Traducao.Instancia["PdfColPvl"]}:{Truncar(PrecoPVL ?? 0).ToString("#,##0.00", PtBr)}";

	private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

	/// <summary>FormatarPrecoComMoeda do PegadaMV: duas casas truncadas, moeda da tabela na frente; zero fica vazio.</summary>
	private static string FormatarPreco(decimal? valor, string? moeda)
	{
		if (valor is null or 0)
			return string.Empty;

		var truncado = Truncar(valor.Value);
		return string.IsNullOrWhiteSpace(moeda) ? truncado.ToString("C", PtBr) : $"{moeda.Trim()} {truncado.ToString("N2", PtBr)}";
	}

	private static decimal Truncar(decimal valor) => Math.Truncate(100 * valor) / 100;

	public bool IndPromocional { get; set; }

	/// <summary>"Campeao de venda" - MAX(P.IndCampeaoVenda) no app de referencia.</summary>
	public bool ExibeTrofeu { get; set; }

	public bool ExibeTV { get; set; }

	public bool ExibeNew { get; set; }

	/// <summary>Favoritado no atendimento atual (coracao preenchido/vazio) - TBT_ITEM_ATENDIMENTO. [ObservableProperty] porque o toque na estrela do Detalhe do Produto atualiza isso sem refazer a consulta.</summary>
	[ObservableProperty]
	private bool itemChecado;

	/// <summary>
	/// Produto ja tem alguma quantidade lancada num carrinho aberto do atendimento atual
	/// (TBT_ITEM_CARRINHO) - equivalente ao icone carrinho.png ao lado do favorito na
	/// referencia. So preenchido no Detalhe do Produto (ver CarrinhoService.
	/// ProdutoEstaNoCarrinhoAsync). [ObservableProperty] porque "Incluir" atualiza isso sem
	/// precisar refazer a consulta de Combinacoes.
	/// </summary>
	[ObservableProperty]
	private bool itemEstaNoCarrinho;

	/// <summary>Sigla da fabrica/linha (ex: "R.B P1") - so aparece se MostraSigla (toggle global na tira branca).</summary>
	public string? Sigla { get; set; }

	[ObservableProperty]
	private bool mostraSigla;

	public bool ExibeProntaEntrega { get; set; }

	public int? Estoque { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ExibeQtdEstoque))]
	private bool mostraQtdEstoque;

	/// <summary>
	/// "Somente Pronta Entrega": preenchido so na tela de Combinacoes (CatalogoService.
	/// BuscarProdutosPorModeloAsync) - o produto so tem giro como venda avulsa de estoque, sem
	/// semana de producao vigente. Esconde a grade de tamanhos editavel no Detalhe do Produto e
	/// mostra o aviso "Semana de producao nao disponivel" (ver ProdutoDetalheViewModel.IsMostraGrade).
	/// </summary>
	public bool IsSoPE { get; set; }

	public int? EstoqueFuturo { get; set; }

	public int? EstoqueAvulso { get; set; }

	/// <summary>Numero embaixo do caminhao; no azul (somente estoque) so quando ha pronta entrega disponivel.</summary>
	public bool ExibeQtdEstoque => MostraQtdEstoque && (IsSoPE ? Estoque > 0 : ExibeProntaEntrega);

	public bool ExibeCaixaAzul { get; set; }

	public bool ExibeForaLinha { get; set; }

	/// <summary>TBT_PRODUTO.IndEstoqueAvulso - so preenchido na tela de Combinacoes. Badge "Estoque Avulso" no trilho direito do Detalhe do Produto.</summary>
	public bool ExibeEstoqueAvulso { get; set; }

	/// <summary>
	/// Campos so preenchidos na tela de Combinacoes (usados no Detalhe do Produto, aberto a
	/// partir de um card de la - ver ProdutoDetalheViewModel). "P.CodProduto || ' - ' ||
	/// UPPER(P.Descricao)" no app de referencia - titulo do cabecalho do detalhe.
	/// </summary>
	public string DescricaoProdutoModelo { get; set; } = string.Empty;

	/// <summary>Texto do card das Combinacoes (ex: "131221-01 ANILINA PINHAO 24L N:37 A 44").</summary>
	public string? DescricaoCompleta { get; set; }

	public string? DescricaoFabrica { get; set; }

	public string? DescricaoLinha { get; set; }

	/// <summary>Corrugados do modelo, como no cadastro ("12|10").</summary>
	public string? TamanhoCorrugado { get; set; }

	/// <summary>Seta vermelha pra baixo - mesmo indicador visual de "tem desconto" que ExibeSetaBaixoVermelha na referencia (Desconto > 0).</summary>
	public bool ExibeSetaBaixoVermelha { get; set; }

	/// <summary>Etiqueta "Promocao" no detalhe - igual a IndPromocional, mantido como campo separado pra bater com o nome do app de referencia.</summary>
	public bool ExibeEtiquetaPromocao { get; set; }

	/// <summary>PVL (preco de venda ao lojista) - TBT_ITEM_TABELA_PRECO.PrecoPVL, exibido no Detalhe do Produto.</summary>
	public decimal? PrecoPVL { get; set; }

	/// <summary>
	/// M.CodLinha - so preenchido na tela de Combinacoes, usado no Detalhe do Produto pra
	/// resolver Tipo Pedido/Semana de producao (ambos dependem da Linha do modelo, nao do
	/// produto especifico).
	/// </summary>
	public string? CodLinha { get; set; }
}
