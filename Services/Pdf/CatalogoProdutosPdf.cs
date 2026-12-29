using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PegadaMVM.Models;

namespace PegadaMVM.Services.Pdf;

/// <summary>
/// "Catalogo de Produtos" - porte do PrintService.ImprimirCatalogo do PegadaMV: A4, duas colunas de cores com foto,
/// preco, icones e estoques. As medidas sao as que o iTextSharp produzia la.
/// </summary>
public sealed class CatalogoProdutosPdf
{
	private const double Largura = 595;
	private const double Altura = 842;
	private const double Margem = 10;
	private const double Topo = 5;

	/// <summary>Abaixo daqui fica o rodape.</summary>
	private const double LimiteInferior = 820;

	private const double LarguraColuna = (Largura - 2 * Margem) / 2;
	private const double Recuo = 2;
	private const double AcimaFoto = 20;
	private const double AbaixoFoto = 10;

	private const double Corpo = 7.5;
	private const double LarguraFoto = 220;
	private const double AlturaSemFoto = 180;
	private const double LarguraMaximaFoto = 280;
	private const double AlturaMaximaFoto = 300;
	private const double LarguraIconeEstoque = 22;

	private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

	private readonly ImpressaoCatalogo _dados;
	private readonly Func<string, string> _texto;
	private readonly Dictionary<string, XImage?> _recursos = [];
	private readonly XFont _negrito;

	private PdfDocument _documento = null!;
	private XGraphics _gfx = null!;

	private CatalogoProdutosPdf(ImpressaoCatalogo dados, Func<string, string> texto)
	{
		FonteRoboto.Registrar();
		_dados = dados;
		_texto = texto;
		_negrito = new XFont(FonteRoboto.Familia, Corpo, XFontStyleEx.Bold);
	}

	/// <param name="texto">Traducao pela chave.</param>
	public static Task GerarAsync(string arquivo, ImpressaoCatalogo dados, Func<string, string> texto) =>
		new CatalogoProdutosPdf(dados, texto).DesenharAsync(arquivo);

	private async Task DesenharAsync(string arquivo)
	{
		using var documento = _documento = new PdfDocument();
		var fotos = new Dictionary<string, XImage?>();

		NovaPagina(comRodape: false);
		var y = Cabecalho() + 10;
		string? modeloAnterior = null;

		foreach (var linha in MontarLinhas())
		{
			var celulas = new List<Celula>();
			foreach (var produto in linha)
				celulas.Add(PrepararCelula(produto, await ObterFotoAsync(produto.CodProdutoFoto)));

			var altura = celulas.Max(c => c.Altura);
			var modeloNovo = _dados.Opcoes.QuebraPorModelo && modeloAnterior is not null && modeloAnterior != linha[0].CodModelo;
			if (modeloNovo || y + altura > LimiteInferior)
			{
				NovaPagina(comRodape: true);
				y = Topo;
			}

			for (var i = 0; i < celulas.Count; i++)
				Desenhar(celulas[i], Margem + i * LarguraColuna, y, altura);

			y += altura;
			modeloAnterior = linha[0].CodModelo;
		}

		_gfx.Dispose();
		documento.Save(arquivo);

		foreach (var imagem in fotos.Values.Concat(_recursos.Values))
			imagem?.Dispose();

		// Cores que dividem a mesma foto gravam a imagem uma vez so.
		async Task<XImage?> ObterFotoAsync(string? codigo)
		{
			if (string.IsNullOrEmpty(codigo))
				return null;
			if (!fotos.TryGetValue(codigo, out var foto))
				fotos[codigo] = foto = RecursoPdf.CriarImagem(await _dados.BuscarFotoAsync(codigo));
			return foto;
		}
	}

	/// <summary>Duas cores por linha; com quebra por modelo, a linha nao mistura modelos.</summary>
	private IEnumerable<ProdutoImpresso[]> MontarLinhas()
	{
		if (!_dados.Opcoes.QuebraPorModelo)
			return _dados.Produtos.Chunk(2);

		var grupos = new List<List<ProdutoImpresso>>();
		foreach (var produto in _dados.Produtos)
		{
			if (grupos.Count == 0 || grupos[^1][0].CodModelo != produto.CodModelo)
				grupos.Add([]);
			grupos[^1].Add(produto);
		}

		return grupos.SelectMany(g => g.Chunk(2));
	}

	private void NovaPagina(bool comRodape)
	{
		_gfx?.Dispose();
		var pagina = _documento.AddPage();
		pagina.Width = XUnit.FromPoint(Largura);
		pagina.Height = XUnit.FromPoint(Altura);
		_gfx = XGraphics.FromPdfPage(pagina);

		// Como no PegadaMV, a primeira pagina sai sem rodape.
		if (comRodape)
			Centralizado("MobiliVendas - Intermidia", new XFont(FonteRoboto.Familia, 8, XFontStyleEx.Bold), Largura / 2, 837);
	}

	/// <summary>Logo, titulo e versao/usuario/data, so na primeira pagina. Devolve onde termina.</summary>
	private double Cabecalho()
	{
		const double larguraLogo = 150;
		const double coluna = (Largura - 2 * Margem) / 3;

		var alturaLogo = 0d;
		using (var logo = RecursoPdf.CriarImagem(_dados.Logo) ?? RecursoPdf.CriarImagem(RecursoPdf.Ler(RecursoPdf.Logo)))
		{
			if (logo is not null)
			{
				alturaLogo = larguraLogo * logo.PixelHeight / logo.PixelWidth;
				_gfx.DrawImage(logo, Margem + (coluna - larguraLogo) / 2, Topo, larguraLogo, alturaLogo);
			}
		}

		Centralizado("CATÁLOGO DE PRODUTOS", new XFont(FonteRoboto.Familia, 12, XFontStyleEx.Bold), Largura / 2, 19);

		var normal = new XFont(FonteRoboto.Familia, Corpo, XFontStyleEx.Regular);
		ADireita(_dados.Versao, normal, 581, 16.5);
		ADireita($"{_texto("PdfLblUsuario")}: {_dados.Usuario}", normal, 581, 28);
		ADireita($"{_texto("PdfLblData")} {DateTime.Now.ToString("dd/MM/yy", Invariante)}", normal, 581, 39.5);

		var fim = Topo + Math.Max(alturaLogo, 38);
		_gfx.DrawLine(XPens.Black, Margem, fim, Largura - Margem, fim);
		return fim;
	}

	// ------------------------------------------------------------------ Celulas

	private sealed record Celula(ProdutoImpresso Produto, XImage? Foto, double LarguraFoto, double AlturaFoto, List<string> Titulo, List<string> Descricao)
	{
		public double Altura => 2 * Recuo + AcimaFoto + AlturaFoto + AbaixoFoto + AlturaTexto(Titulo) + AlturaTexto(Descricao);
	}

	private static double AlturaTexto(List<string> linhas) => 2 * Recuo + Corpo * linhas.Count;

	private Celula PrepararCelula(ProdutoImpresso produto, XImage? foto)
	{
		var (largura, altura) = (LarguraFoto, AlturaSemFoto);
		if (foto is not null)
		{
			(largura, altura) = _dados.TamanhoFoto ?? (LarguraFoto, LarguraFoto * foto.PixelHeight / foto.PixelWidth);

			// Foto em pe deixaria a linha maior que a pagina.
			if (altura > AlturaMaximaFoto || largura > LarguraMaximaFoto)
			{
				var reducao = Math.Min(Math.Min(largura, LarguraMaximaFoto) / largura, AlturaMaximaFoto / altura);
				(largura, altura) = (largura * reducao, altura * reducao);
			}
		}

		return new Celula(produto, foto, largura, altura, Quebrar(produto.Descricao), Quebrar(produto.DescricaoCompleta));
	}

	private void Desenhar(Celula celula, double x, double y, double alturaLinha)
	{
		var produto = celula.Produto;
		var opcoes = _dados.Opcoes;
		var esquerda = x + Recuo;
		var direita = x + LarguraColuna - Recuo;
		var centro = (esquerda + direita) / 2;
		var topo = y + Recuo;
		var topoFoto = topo + AcimaFoto;
		var fimFoto = topoFoto + celula.AlturaFoto + AbaixoFoto;

		if ((celula.Foto ?? Recurso(RecursoPdf.ImagemNaoDisponivel)) is { } foto)
			_gfx.DrawImage(foto, centro - celula.LarguraFoto / 2, topoFoto, celula.LarguraFoto, celula.AlturaFoto);

		if (opcoes.ExibirPreco)
		{
			ADireita(produto.Preco, _negrito, direita - 5, topo + 15);
			ADireita(produto.PrecoPVL, _negrito, direita - 5, topo + 28);
		}

		if (opcoes.ExibirIcones)
		{
			var yIcone = topo + 6;
			foreach (var (exibe, icone) in new[] { (produto.Promocao, "icon_promocao.png"), (produto.CampeaoVenda, "icon_trofeu.png"), (produto.Midia, "icon_tv.png") })
			{
				if (!exibe)
					continue;
				Icone(icone, esquerda + 5, yIcone, 14);
				yIcone += 22;
			}
		}

		// So com "Exibir Estoque" os icones de estoque tambem saem: sem eles nao se sabe de qual estoque e cada numero.
		if (opcoes.ExibirIcones || opcoes.ExibirEstoque)
			Estoques(produto, Math.Min(centro + celula.LarguraFoto / 2 + 3, direita - LarguraIconeEstoque), topoFoto, fimFoto);

		var yTexto = Texto(celula.Titulo, centro, fimFoto);
		Texto(celula.Descricao, centro, yTexto);
	}

	/// <summary>Coluna a direita da foto: avulso, caminhao e, embaixo, a caixa azul do estoque futuro.</summary>
	private void Estoques(ProdutoImpresso produto, double x, double topoFoto, double fimFoto)
	{
		var y = topoFoto + 65;

		// Foto baixa: sobe a coluna para o estoque futuro nao cair sobre a descricao.
		if (produto.TemEstoqueFuturo)
			y = Math.Min(y, Math.Max(fimFoto - 70, topoFoto + 36));

		if (produto.TemEstoqueAvulso)
			Estoque("icon_estoque_avulso.png", produto.EstoqueAvulso, x + 2, y - 32, 18, y - 4);
		if (produto.SomenteEstoque || produto.ProntaEntrega)
			Estoque(produto.SomenteEstoque ? "icon_sope.png" : "icon_pronta_entrega.png", produto.Estoque, x, y, LarguraIconeEstoque, y + 32);
		if (produto.TemEstoqueFuturo)
			Estoque("icon_caixa_azul.jpeg", produto.EstoqueFuturo, x + 2, y + 38, 18, y + 66);

		void Estoque(string icone, int? quantidade, double xIcone, double yIcone, double tamanho, double linhaBase)
		{
			Icone(icone, xIcone, yIcone, tamanho);
			if (_dados.Opcoes.ExibirEstoque && quantidade is { } valor and not 0)
				ADireita(valor.ToString(Invariante), _negrito, x + LarguraIconeEstoque, linhaBase);
		}
	}

	// ------------------------------------------------------------------ Desenho

	private XImage? Recurso(string nome)
	{
		if (!_recursos.TryGetValue(nome, out var imagem))
			_recursos[nome] = imagem = RecursoPdf.CriarImagem(RecursoPdf.Ler(nome));
		return imagem;
	}

	private void Icone(string nome, double x, double y, double tamanho)
	{
		if (Recurso(nome) is { } icone)
			_gfx.DrawImage(icone, x, y, tamanho, tamanho);
	}

	/// <summary>Escreve as linhas centralizadas e devolve onde o paragrafo termina.</summary>
	private double Texto(List<string> linhas, double centro, double y)
	{
		for (var i = 0; i < linhas.Count; i++)
			Centralizado(linhas[i], _negrito, centro, y + Recuo + Corpo * (i + 1));
		return y + AlturaTexto(linhas);
	}

	private void Centralizado(string texto, XFont fonte, double centro, double linhaBase) =>
		_gfx.DrawString(texto, fonte, XBrushes.Black, centro, linhaBase, XStringFormats.BaseLineCenter);

	private void ADireita(string texto, XFont fonte, double direita, double linhaBase) =>
		_gfx.DrawString(texto, fonte, XBrushes.Black, direita, linhaBase, XStringFormats.BaseLineRight);

	/// <summary>Quebra por palavra na largura da coluna; sem texto, uma linha vazia, que ocupa o mesmo lugar.</summary>
	private List<string> Quebrar(string? texto)
	{
		const double largura = LarguraColuna - 4 * Recuo;
		var linhas = new List<string>();
		var linha = string.Empty;
		foreach (var palavra in (texto ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
		{
			var maior = linha.Length == 0 ? palavra : $"{linha} {palavra}";
			if (linha.Length > 0 && _gfx.MeasureString(maior, _negrito).Width > largura)
			{
				linhas.Add(linha);
				linha = palavra;
			}
			else
			{
				linha = maior;
			}
		}

		linhas.Add(linha);
		return linhas;
	}
}
