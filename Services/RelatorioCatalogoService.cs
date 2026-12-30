using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services.Pdf;
using PegadaMVM.Services.Sync;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services;

/// <summary>Imprimir do Catalogo: todas as cores da consulta da tela, em PDF ou como planilha enviada pelo servidor.</summary>
public class RelatorioCatalogoService(
	DatabaseService databaseService,
	CatalogoService catalogoService,
	ImagensRelatorioService imagensService,
	ParametroSincronizacaoStore parametros,
	SyncApiClient syncApiClient,
	SessaoService sessaoService)
{
	/// <summary>Acima disso o servidor nao aceita a planilha.</summary>
	public const int MaximoPlanilha = 500;

	private const string ChaveUploadUrl = "UPLOADURL";

	/// <summary>A foto sai com 220 pontos de largura: 600 pixels aguentam zoom e impressao sem pesar o PDF.</summary>
	private const int LadoFoto = 600;

	private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
	private static readonly JsonSerializerOptions OpcoesJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	/// <summary>Devolve o caminho do PDF; nulo se a consulta nao tiver mais nenhum produto.</summary>
	public async Task<string?> GerarPdfAsync(ConsultaCatalogo consulta, OpcoesPdfCatalogo opcoes)
	{
		var produtos = await catalogoService.BuscarProdutosAsync(consulta);
		if (produtos.Count == 0)
			return null;

		var fotos = imagensService.LerFotos(produtos.Select(p => p.CodProdutoFoto), LadoFoto);
		var dados = new ImpressaoCatalogo
		{
			Versao = $"{Traducao.Instancia["LoginLblVersao"]} {await parametros.ObterVersaoSistemaAsync()}",
			Usuario = sessaoService.UsuarioLogado?.Nome ?? string.Empty,
			Logo = await imagensService.BuscarLogoAsync(),
			Opcoes = opcoes,
			Produtos = produtos.Select(MontarProduto).ToList(),
			TamanhoFoto = await BuscarTamanhoFotoAsync(),
			BuscarFotoAsync = codigo => fotos[codigo],
		};

		var arquivo = Path.Combine(FileSystem.CacheDirectory, $"CATALOGO_{DateTime.Now:dd_MM_yyyy}.pdf");
		await Task.Run(() => CatalogoProdutosPdf.GerarAsync(arquivo, dados, chave => Traducao.Instancia[chave]));
		return arquivo;
	}

	private static ProdutoImpresso MontarProduto(ModeloCatalogo produto) => new()
	{
		CodModelo = produto.CodModelo,
		CodProdutoFoto = produto.CodProdutoFoto,
		Descricao = produto.Descricao.Trim(),
		DescricaoCompleta = produto.DescricaoCompleta,
		Preco = string.IsNullOrEmpty(produto.CodTabelaPreco)
			? string.Empty
			: $"{produto.Moeda}:{(Math.Truncate(100 * (produto.PrecoPor ?? 0)) / 100).ToString("#,##0.00", PtBr)}",
		PrecoPVL = produto.PrecoPVLTexto,
		Promocao = produto.ExibeEtiquetaPromocao,
		CampeaoVenda = produto.ExibeTrofeu,
		Midia = produto.ExibeTV,
		ProntaEntrega = produto.ExibeProntaEntrega,
		SomenteEstoque = produto.IsSoPE,
		TemEstoqueFuturo = produto.ExibeCaixaAzul,
		TemEstoqueAvulso = produto.ExibeEstoqueAvulso,
		Estoque = produto.Estoque,
		EstoqueFuturo = produto.EstoqueFuturo,
		EstoqueAvulso = produto.EstoqueAvulso,
	};

	private async Task<(double Largura, double Altura)?> BuscarTamanhoFotoAsync()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql("CAT_DIMENSOES_FOTO_PDF_GET", "Query");
		var linha = (await conexao.QueryAsync<OpcaoFiltro>(sql, valores)).FirstOrDefault();

		return Medida(linha?.Codigo) is { } largura && Medida(linha?.Descricao) is { } altura ? (largura, altura) : null;

		static double? Medida(string? texto) =>
			double.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out var valor) && valor > 0 ? valor : null;
	}

	// ------------------------------------------------------------------ Planilha

	/// <summary>
	/// Quem monta a planilha e manda o e-mail e o servidor (PutCatalogoExcel). Devolve nulo, sem enviar, quando ha
	/// produtos demais.
	/// </summary>
	public async Task<RetornoEnvio?> EnviarPlanilhaAsync(ConsultaCatalogo consulta, string email)
	{
		if ((await catalogoService.BuscarProdutosAsync(consulta)).Count > MaximoPlanilha)
			return null;

		var json = JsonSerializer.Serialize(new
		{
			CATALOGOEXCEL = (await catalogoService.BuscarProdutosPlanilhaAsync(consulta)).Select(MontarLinha).ToList(),
			EMAIL = email,
			CLIENTE = await MontarClienteAsync(consulta.CodPessoaCliente),
			LANGUAGE = Traducao.Instancia.Idioma,
		}, OpcoesJson);

		try
		{
			var retorno = await syncApiClient.EnviarCatalogoPlanilhaAsync(await parametros.ObterValorAsync(ChaveUploadUrl) ?? string.Empty, json);
			LogTransmissao.Registrar($"PutCatalogoExcel: retorno {retorno}");
			return retorno;
		}
		catch (Exception ex)
		{
			LogTransmissao.RegistrarErro("PutCatalogoExcel", ex);
			throw;
		}
	}

	private static object MontarLinha(ProdutoPlanilha produto) => new
	{
		CODMODELO = produto.CodProduto,
		COR = produto.DescricaoCor,
		// Disponibilidade e tamanho nao vem na consulta do catalogo: o PegadaMV tambem os manda nulos.
		DISPONIVEL = (string?)null,
		QTDCX = produto.QtdCaixa,
		TAMANHO = (string?)null,
		ESTOQUE = produto.Estoque ?? 0,
		CODFOTO = produto.CodProdutoFoto,
		VALORUNITARIO = produto.PrecoPor ?? 0,
		PRECOORIGINAL = produto.PrecoOriginal ?? 0,
		PRECOPVL = produto.PrecoPVL ?? 0,
		AGRUPADOR = produto.Agrupador ?? string.Empty,
		VALORUNITARIOLIQUIDO = (produto.PrecoPor ?? 0).ToString("0.00", CultureInfo.InvariantCulture),
		VALORTOTALLIQUIDO = "0.00",
		DERIVACOES = (produto.Agrupador ?? string.Empty)
			.Split('|', StringSplitOptions.RemoveEmptyEntries)
			.Select(tamanho => new { DESCRICAODERIVACAO = tamanho })
			.ToList(),
	};

	private async Task<object> MontarClienteAsync(string? codPessoaCliente)
	{
		if (codPessoaCliente is null)
			return new { };

		var conexao = await databaseService.ObterConexaoAsync();
		var usuario = sessaoService.UsuarioLogado;
		var (sql, valores) = ManagerQuery.MakeSql("CAT_PLANILHA_CLIENTE_GET", "Query",
			new { CodPessoaCliente = codPessoaCliente, CodPessoa = usuario?.CodPessoa, CodTipoPessoa = usuario?.CodTipoPessoa });

		if ((await conexao.QueryAsync<LinhaCliente>(sql, valores)).FirstOrDefault() is not { } cliente)
			return new { };

		return new
		{
			CNPJ = cliente.Cnpj,
			RAZAOSOCIAL = cliente.RazaoSocial,
			NOMEFANTASIA = cliente.NomeFantasia,
			TELEFONECLIENTE = cliente.Telefone,
			REPRESENTANTE = cliente.Representante,
			PREPOSTO = cliente.Preposto,
		};
	}

	private class LinhaCliente
	{
		public string? Cnpj { get; set; }
		public string? RazaoSocial { get; set; }
		public string? NomeFantasia { get; set; }
		public string? Telefone { get; set; }
		public string? Representante { get; set; }
		public string? Preposto { get; set; }
	}
}
