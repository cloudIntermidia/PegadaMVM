using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PegadaMVM.Models;

namespace PegadaMVM.Services.Pdf;

/// <summary>
/// "Relatorio de Pronta Entrega" - porte do ProntaEntregaPdfPegada do PegadaMV (GerarPdf do PegadaIOS): pagina Carta
/// desenhada em coordenadas fixas, com origem no canto superior esquerdo.
/// </summary>
public sealed class RelatorioProntaEntregaPdf
{
	private const double Largura = 612;
	private const double Altura = 792;
	private const double Margem = 50;
	private const double PassoTamanho = 23;
	private const double LarguraTamanho = PassoTamanho - 4;

	/// <summary>Coluna em que comecam os tamanhos da grade.</summary>
	private const double InicioGrade = 182;

	private enum Letra { Sistema, Arial, Negrito }

	private enum Lado { Esquerda, Centro, Direita }

	/// <summary>O que fazer com o texto maior que a caixa.</summary>
	private enum Corte { Nenhum, Reticencias, Recorte, PorPalavra }

	private static readonly XBrush Preto = XBrushes.Black;
	private static readonly XBrush Branco = XBrushes.White;
	private static readonly XBrush Cinza = new XSolidBrush(XColor.FromArgb(128, 128, 128));
	private static readonly XBrush CinzaClaro = new XSolidBrush(XColor.FromArgb(170, 170, 170));
	private static readonly XBrush CinzaEscuro = new XSolidBrush(XColor.FromArgb(85, 85, 85));
	private static readonly XBrush Azul = new XSolidBrush(XColor.FromArgb(0, 0, 255));
	private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

	private readonly ImpressaoProntaEntrega _dados;
	private readonly Func<string, string> _texto;
	private readonly string _hoje = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
	private readonly Dictionary<(bool Negrito, double Tamanho), XFont> _fontes = [];
	private readonly Dictionary<string, XImage?> _fotos = [];

	private PdfPage _pagina = null!;
	private XGraphics _gfx = null!;

	private RelatorioProntaEntregaPdf(ImpressaoProntaEntrega dados, Func<string, string> texto)
	{
		_dados = dados;
		_texto = texto;
	}

	/// <param name="texto">Traducao pela chave.</param>
	public static Task GerarAsync(string arquivo, ImpressaoProntaEntrega dados, Func<string, string> texto) =>
		new RelatorioProntaEntregaPdf(dados, texto).DesenharAsync(arquivo);

	private async Task DesenharAsync(string arquivo)
	{
		FonteRoboto.Registrar();
		using var documento = new PdfDocument();

		NovaPagina(documento);
		Cabecalho();
		TitulosColunas();

		double y = 215;
		var total = 0;
		foreach (var item in _dados.Itens)
		{
			var grades = _dados.Grades(item);
			if (y + 140 + grades.Count * 36 > Altura)
			{
				NovaPagina(documento);
				y = 30;
			}

			total += Grades(grades, y);
			Foto(item, await ObterFotoAsync(item.CodProdutoFoto), y);
			Item(item, y);

			y += (grades.Count == 1 ? 140 : 100 + grades.Count * 36) + 15;
			Linha(Margem - 30, Largura - 23, y, 2, Cinza);
		}

		Escrever($"{_texto("PdfPETotalPares")}: {total}", Letra.Negrito, 9, Margem + 387, y + 10, 140, corte: Corte.Recorte);
		_gfx.Dispose();

		documento.Save(arquivo);
		foreach (var foto in _fotos.Values)
			foto?.Dispose();
	}

	private void NovaPagina(PdfDocument documento)
	{
		_gfx?.Dispose();
		_pagina = documento.AddPage();
		_pagina.Width = XUnit.FromPoint(Largura);
		_pagina.Height = XUnit.FromPoint(Altura);
		_gfx = XGraphics.FromPdfPage(_pagina);
		Rodape();
	}

	// ------------------------------------------------------------------ Cabecalho e rodape

	private void Cabecalho()
	{
		const double y = Margem;
		const double coluna2 = Margem + 210;
		const double coluna3 = Margem + 448;

		using (var logo = RecursoPdf.CriarImagem(_dados.Logo) ?? RecursoPdf.CriarImagem(RecursoPdf.Ler(RecursoPdf.Logo)))
			Imagem(logo, Margem, y - 30, 100, 37);

		Escrever(_texto("PdfPETitulo"), Letra.Sistema, 12, Margem + 200, y - 10, 200);
		Escrever("AFV Pegada", Letra.Negrito, 7, Margem + 466, y - 30, 100);
		Escrever($"{_texto("PdfPEVersao")}: {_dados.Versao}", Letra.Negrito, 7, Margem + 464, y - 15, 80);
		// "Data::" sai com os dois-pontos repetidos, como no PegadaIOS.
		Escrever($"{_texto("PdfPEData")}: {_hoje}", Letra.Negrito, 7, Margem + 447, y - 5, 80);
		Linha(Margem, Largura - Margem, y + 15, 1, CinzaEscuro);

		// Produto, Estilo, Disponibilidade e Descricao sao so rotulos: o PegadaIOS deixou de preenche-los.
		Campo(_texto("PdfPEFabrica"), _dados.Fabrica, Margem, Margem + 35, y + 30);
		Campo(_texto("PdfPESegmento"), _dados.Segmento, Margem, Margem + 45, y + 45);
		Campo(_texto("PdfPEProduto"), null, Margem, 0, y + 60);
		Campo($"{_texto("PdfPEEstilo")}:", null, Margem, 0, y + 75);
		Campo($"{_texto("PdfPELinha")}:", _dados.Linha, coluna2, Margem + 240, y + 30);
		Campo(_texto("PdfPEDisponibilidade"), null, coluna2, 0, y + 45);
		Campo($"{_texto("PdfPEDescricao")}:", null, coluna2, 0, y + 60);

		var filtros = _dados.Consulta ?? new ConsultaProntaEntrega();
		Opcao($"{_texto("PdfPEEstoqueFuturo")}:", filtros.EstoqueFuturo, coluna2, Margem + 330, y + 90);
		Opcao($"{_texto("PdfPEEstoqueDisponivel")}:", filtros.EstoqueCaixa, coluna2, Margem + 330, y + 105);
		Opcao(_texto("PdfPECampeaoVenda"), filtros.CampeaoVenda, coluna2, Margem + 330, y + 120);

		Opcao(_texto("PdfPENovidade"), filtros.Novidade, coluna3, Margem + 503, y + 30);
		Opcao(_texto("PdfPEMidia"), filtros.Midia, coluna3, Margem + 503, y + 45);
		Opcao(_texto("PdfPEPromocional"), filtros.Promocional, coluna3, Margem + 503, y + 60);
		Opcao("Est. Avulso", filtros.EstoqueAvulso, coluna3, Margem + 503, y + 75);
		Opcao(_texto("PdfPEFavoritos"), filtros.Favoritos, coluna3, Margem + 503, y + 90);
		Opcao("Mídia Aux.", filtros.MidiaAuxiliar, coluna3, Margem + 503, y + 105);
		Opcao("Recomend.", filtros.Recomendacao, coluna3, Margem + 503, y + 120);
	}

	private void Campo(string rotulo, string? valor, double xRotulo, double xValor, double y)
	{
		Escrever(rotulo, Letra.Negrito, 7, xRotulo, y, 150, corte: Corte.PorPalavra);
		Escrever(valor, Letra.Sistema, 7, xValor, y, 150, corte: Corte.PorPalavra);
	}

	private void Opcao(string rotulo, bool marcada, double xRotulo, double xValor, double y) =>
		Campo(rotulo, marcada ? "[x]" : "[ ]", xRotulo, xValor, y);

	/// <summary>Titulos das colunas, so na primeira pagina.</summary>
	private void TitulosColunas()
	{
		Titulo(_texto("PdfPEColunaProduto"), 23, 149);
		Titulo(_texto("PdfPEDescricao"), 176, 220);
		Titulo(_dados.ExibirPreco ? _texto("PdfPEColunaPreco") : null, 400, 50);
		Titulo(_texto("PdfPEColunaFabrica"), 454, 130);

		void Titulo(string? texto, double x, double largura)
		{
			CaixaCinza(x, 195, largura, 20);
			Escrever(texto, Letra.Sistema, 9, x, 200, largura, Lado.Centro, Branco, Corte.Reticencias);
		}
	}

	/// <summary>"Por:" sai em branco, como no PegadaIOS. Os vaos equivalem aos espacos do texto original.</summary>
	private void Rodape()
	{
		const double espaco = 2.37;
		var x = Margem;
		Parte($"{_texto("PdfPEDesenvolvidoPor")} Intermidia", 22);
		Parte($"{_texto("PdfPEEmitidoEm")}: {_hoje}", 22);
		Parte(_texto("PdfPEPor"), 15);
		Parte($"{_texto("PdfPEVersao")}: {_dados.Versao}", 0);

		void Parte(string texto, int espacos)
		{
			Escrever(texto, Letra.Sistema, 7, x, Altura - 15, 600);
			x += Medir(texto, Letra.Sistema, 7) + espacos * espaco;
		}
	}

	// ------------------------------------------------------------------ Itens

	/// <summary>Uma grade por linha e o total do item embaixo; devolve os pares do item.</summary>
	private int Grades(IReadOnlyList<GradeImpressa> grades, double topo)
	{
		double altura = 0;
		for (var i = 0; i < grades.Count; i++)
		{
			// Da segunda grade em diante sobra lugar para os tamanhos BR do cliente estrangeiro.
			Grade(grades[i], topo + altura + 30 + (i == 0 ? 0 : 10));
			altura += 40;
		}

		altura += grades.Count == 1 ? 15 : 30;

		var total = grades.Sum(g => g.TotalPares);
		Escrever($"{_texto("PdfPETPares")}:", Letra.Negrito, 6, 375, topo + altura + 36, 80, Lado.Centro, corte: Corte.Reticencias);
		Escrever(total.ToString(CultureInfo.InvariantCulture), Letra.Sistema, 6, 425, topo + altura + 36, 50, Lado.Centro, corte: Corte.Reticencias);
		_gfx.DrawRectangle(Preto, 370, topo + altura + 32, 100, 0.5);
		return total;
	}

	private void Grade(GradeImpressa grade, double y)
	{
		var x = InicioGrade;
		if (_dados.Estrangeiro && grade.Tamanhos.Count > 0)
		{
			Tamanho("BR", x, y + 13, y + 15);
			Tamanho("EX", x, y + 26, y + 28);
			x += PassoTamanho;
		}

		foreach (var tamanho in grade.Tamanhos)
		{
			if (_dados.Estrangeiro)
				Tamanho(tamanho.Descricao, x, y + 13, y + 15);
			Tamanho(_dados.Estrangeiro ? tamanho.DescricaoPais : tamanho.Descricao, x, y + 26, y + 28);
			Tamanho(tamanho.Pares.ToString(CultureInfo.InvariantCulture), x, y + 39, y + 41);
			x += PassoTamanho;
		}

		_gfx.DrawRectangle(Cinza, 375, y + 38, 100, 0.5);
		Coluna(_texto("PdfPEQtd"), grade.ParesCaixa, 375);
		Coluna(_texto("PdfPECaixas"), grade.QtdCaixas, 405);
		Coluna(_texto("PdfPEPares"), grade.TotalPares, 435);

		void Tamanho(string texto, double xCaixa, double yCaixa, double yTexto)
		{
			CaixaCinza(xCaixa, yCaixa, LarguraTamanho, 10);
			Escrever(texto, Letra.Negrito, 6, xCaixa, yTexto, LarguraTamanho, Lado.Centro, Branco, Corte.Reticencias);
		}

		void Coluna(string titulo, int valor, double xColuna)
		{
			Escrever(titulo, Letra.Negrito, 6, xColuna, y + 28, 40, Lado.Centro, corte: Corte.Reticencias);
			Escrever(valor.ToString(CultureInfo.InvariantCulture), Letra.Sistema, 6, xColuna, y + 44, 40, Lado.Centro, corte: Corte.Reticencias);
		}
	}

	private void Foto(ModeloProntaEntrega item, XImage? foto, double y)
	{
		Imagem(foto, Margem, y + 24, 100, 75);

		var codigo = (item.CodProdutoFoto ?? string.Empty).Replace(" ", string.Empty);
		Link(_texto("PdfPEBaixarImagem"), $"https://www.pegada.com.br/uploadimagens/{codigo}.jpg", Margem + 17, y + 94, 60, linhas: 2);

		Escrever("Disponível para faturamento:", Letra.Sistema, 7, Margem - 25, y + 121, 150, Lado.Centro, corte: Corte.Reticencias);
		Escrever(item.DataDisponibilidade, Letra.Negrito, 12, Margem - (item.DataDisponibilidade == ModeloProntaEntrega.Disponivel ? 23 : 32), y + 129, 110,
			Lado.Direita, CinzaEscuro, Corte.Recorte);
	}

	private void Item(ModeloProntaEntrega item, double y)
	{
		Escrever(item.CodProdutoFoto, Letra.Sistema, 7, Margem + 17, y + 10, 60, Lado.Centro, corte: Corte.Reticencias);
		Escrever(item.DescricaoCompleta, Letra.Sistema, 7, Margem + 132, y + 10, 220, corte: Corte.Reticencias);
		Escrever(item.DescricaoFabrica, Letra.Sistema, 7, Margem + 410, y + 10, 130, corte: Corte.Recorte);

		if (!_dados.ExibirPreco)
			return;

		if (item.ItemEPromocao)
		{
			Escrever($"{_texto("PdfPEPrecoDe")} {Valor(item.PrecoOriginal)}", Letra.Arial, 6, Margem + 353, y + 10, 50, Lado.Direita, corte: Corte.Recorte, riscado: true);
			Escrever($"{_texto("PdfPEPor")} {Valor(item.PrecoVenda)}", Letra.Sistema, 7, Margem + 353, y + 18, 50, Lado.Direita, corte: Corte.Recorte);
			Escrever($"{_texto("PdfPEPvl")} {Valor(item.PrecoPVL)}", Letra.Sistema, 7, Margem + 360, y + 28, 50, Lado.Direita, corte: Corte.Recorte);
			Escrever(_texto("PdfPEPromocional"), Letra.Negrito, 14, Margem + 415, y + 48, 110, Lado.Direita, Branco, Corte.Recorte, fundo: CinzaClaro);
			return;
		}

		if (item.PrecoVenda is not null)
			Escrever($"{item.Moeda} {Valor(item.PrecoVenda)}", Letra.Sistema, 7, Margem + 353, y + 10, 50, Lado.Direita, corte: Corte.Recorte);
		if (item.PrecoPVL is not null)
			Escrever($"{_texto("PdfPEPvl")} {Valor(item.PrecoPVL)}", Letra.Sistema, 7, Margem + 353, y + 18, 50, Lado.Direita, corte: Corte.Recorte);
	}

	private static string Valor(decimal? valor) => valor?.ToString("N2", PtBr) ?? string.Empty;

	/// <summary>A foto volta em varios itens (CDs e datas do mesmo produto) e e gravada uma vez so no PDF.</summary>
	private async Task<XImage?> ObterFotoAsync(string? codProdutoFoto)
	{
		var codigo = codProdutoFoto ?? string.Empty;
		if (_fotos.TryGetValue(codigo, out var foto))
			return foto ?? ImagemNaoDisponivel();

		foto = codigo.Length == 0 ? null : RecursoPdf.CriarImagem(await _dados.BuscarFotoAsync(codigo));
		_fotos[codigo] = foto;
		return foto ?? ImagemNaoDisponivel();
	}

	private XImage? ImagemNaoDisponivel()
	{
		if (!_fotos.TryGetValue(RecursoPdf.ImagemNaoDisponivel, out var imagem))
			_fotos[RecursoPdf.ImagemNaoDisponivel] = imagem = RecursoPdf.CriarImagem(RecursoPdf.Ler(RecursoPdf.ImagemNaoDisponivel));
		return imagem;
	}

	// ------------------------------------------------------------------ Desenho

	private void Imagem(XImage? imagem, double x, double y, double largura, double altura)
	{
		if (imagem is not null)
			_gfx.DrawImage(imagem, x, y, largura, altura);
	}

	private void CaixaCinza(double x, double y, double largura, double altura) =>
		_gfx.DrawRectangle(Cinza, x - 1, y - 1, largura + 2, altura + 2);

	private void Linha(double x1, double x2, double y, double espessura, XBrush cor) =>
		_gfx.DrawRectangle(cor, x1, y - espessura / 2, x2 - x1, espessura);

	private XFont Fonte(Letra letra, double tamanho)
	{
		var chave = (letra == Letra.Negrito, tamanho);
		if (!_fontes.TryGetValue(chave, out var fonte))
			_fontes[chave] = fonte = new XFont(FonteRoboto.Familia, tamanho, chave.Item1 ? XFontStyleEx.Bold : XFontStyleEx.Regular);
		return fonte;
	}

	/// <summary>A Roboto e mais estreita que as fontes do original: esticada, o texto ocupa a mesma largura.</summary>
	private static double Escala(Letra letra, double tamanho) => letra switch
	{
		Letra.Sistema => tamanho >= 12 ? 1.045 : 1.08,
		_ => 1,
	};

	private double Medir(string texto, Letra letra, double tamanho) =>
		_gfx.MeasureString(texto, Fonte(letra, tamanho)).Width * Escala(letra, tamanho);

	/// <summary>Uma linha de texto; y e o topo dela, como no drawInRect do iOS.</summary>
	private void Escrever(string? texto, Letra letra, double tamanho, double x, double y, double largura, Lado lado = Lado.Esquerda,
		XBrush? cor = null, Corte corte = Corte.Nenhum, bool riscado = false, XBrush? fundo = null)
	{
		if (string.IsNullOrEmpty(texto))
			return;

		var ocupado = Medir(texto, letra, tamanho);
		if (corte != Corte.Nenhum && ocupado > largura)
		{
			texto = Cortar(texto, letra, tamanho, largura, corte);
			ocupado = Medir(texto, letra, tamanho);
		}

		x += lado switch
		{
			Lado.Centro => (largura - ocupado) / 2,
			Lado.Direita => largura - ocupado,
			_ => 0,
		};
		cor ??= Preto;

		var sistema = letra == Letra.Sistema;
		var linhaBase = y + tamanho * (sistema ? 0.95 : 0.905);
		if (fundo is not null)
			_gfx.DrawRectangle(fundo, x, y, ocupado, tamanho * (sistema ? 1.19 : 1.117));

		DesenharTexto(texto, letra, tamanho, x, linhaBase, cor);

		if (riscado)
			Linha(x, x + ocupado, linhaBase - tamanho * 0.28, tamanho * 0.073, cor);
	}

	private void DesenharTexto(string texto, Letra letra, double tamanho, double x, double linhaBase, XBrush cor)
	{
		var escala = Escala(letra, tamanho);
		var estado = _gfx.Save();
		_gfx.ScaleTransform(escala, 1);
		_gfx.DrawString(texto, Fonte(letra, tamanho), cor, x / escala, linhaBase, XStringFormats.BaseLineLeft);
		_gfx.Restore(estado);
	}

	private string Cortar(string texto, Letra letra, double tamanho, double largura, Corte corte)
	{
		bool Cabe(string trecho) => Medir(trecho, letra, tamanho) <= largura;

		if (corte == Corte.PorPalavra)
		{
			var linha = PrimeiraLinha(texto, Cabe);
			if (Cabe(linha))
				return linha;
			texto = linha;
		}

		var sufixo = corte == Corte.Reticencias ? "…" : string.Empty;
		var tamanhoTexto = texto.Length;
		while (tamanhoTexto > 0 && !Cabe(Trecho()))
			tamanhoTexto--;
		return Trecho();

		string Trecho() => sufixo.Length == 0 ? texto[..tamanhoTexto] : texto[..tamanhoTexto].TrimEnd() + sufixo;
	}

	/// <summary>As palavras que cabem na linha; ao menos uma.</summary>
	private static string PrimeiraLinha(string texto, Func<string, bool> cabe)
	{
		var palavras = texto.Split(' ');
		var linha = palavras[0];
		foreach (var palavra in palavras.Skip(1))
		{
			var maior = $"{linha} {palavra}";
			if (!cabe(maior))
				break;
			linha = maior;
		}

		return linha;
	}

	/// <summary>Texto azul sublinhado, centralizado e quebrado por palavra, que abre o endereco.</summary>
	private void Link(string texto, string endereco, double x, double y, double largura, int linhas)
	{
		const double tamanho = 7;
		const double entrelinha = tamanho * 1.19;

		var resto = texto;
		for (var i = 0; i < linhas && resto.Length > 0; i++)
		{
			var linha = PrimeiraLinha(resto, t => Medir(t, Letra.Sistema, tamanho) <= largura);
			resto = resto[linha.Length..].TrimStart();

			var topo = y + i * entrelinha;
			var ocupado = Medir(linha, Letra.Sistema, tamanho);
			var inicio = x + (largura - ocupado) / 2;
			var linhaBase = topo + tamanho * 0.95;
			DesenharTexto(linha, Letra.Sistema, tamanho, inicio, linhaBase, Azul);
			Linha(inicio, inicio + ocupado, linhaBase + tamanho / 3, tamanho / 15, Azul);

			var area = _gfx.Transformer.WorldToDefaultPage(new XRect(inicio, topo, ocupado, entrelinha));
			_pagina.AddWebLink(new PdfRectangle(area), endereco);
		}
	}
}
