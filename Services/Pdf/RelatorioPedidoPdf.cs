using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PegadaMVM.Models;

namespace PegadaMVM.Services.Pdf;

/// <summary>
/// "Relatorio de Pedidos" - porte do PrintService do PegadaMV (GerarPdf.geraPdfWithPedidoChecked do PegadaIOS): pagina
/// Carta desenhada em coordenadas fixas, com origem no canto superior esquerdo. Cada pedido comeca numa pagina nova.
/// </summary>
public sealed class RelatorioPedidoPdf
{
	private const double Largura = 612;
	private const double Altura = 792;
	private const double Margem = 50;
	private const double Espaco = 4;
	private const double EntreLinhas = 1.19;

	/// <summary>Quanto cada item ocupa.</summary>
	private const double AlturaItem = 80;

	private enum Lado { Esquerda, Centro, Direita }

	private static readonly XBrush Preto = XBrushes.Black;
	private static readonly XBrush Branco = XBrushes.White;
	private static readonly XBrush Cinza = new XSolidBrush(XColor.FromArgb(128, 128, 128));
	private static readonly XBrush CinzaEscuro = new XSolidBrush(XColor.FromArgb(85, 85, 85));
	private static readonly XBrush Azul = new XSolidBrush(XColor.FromArgb(0, 0, 255));

	private readonly ImpressaoPedido _dados;
	private readonly Func<string, string> _texto;
	private readonly Dictionary<(bool Negrito, double Tamanho), XFont> _fontes = [];
	private readonly Dictionary<string, XImage?> _fotos = [];

	private PdfPage _pagina = null!;
	private XGraphics _gfx = null!;

	private RelatorioPedidoPdf(ImpressaoPedido dados, Func<string, string> texto)
	{
		_dados = dados;
		_texto = texto;
	}

	/// <param name="texto">Traducao pela chave.</param>
	public static Task GerarAsync(string arquivo, ImpressaoPedido dados, Func<string, string> texto) =>
		new RelatorioPedidoPdf(dados, texto).DesenharAsync(arquivo);

	private async Task DesenharAsync(string arquivo)
	{
		FonteRoboto.Registrar();
		using var documento = new PdfDocument();
		using var logo = RecursoPdf.CriarImagem(_dados.Logo) ?? RecursoPdf.CriarImagem(RecursoPdf.Ler(RecursoPdf.Logo));

		foreach (var pedido in _dados.Pedidos)
		{
			NovaPagina(documento);
			Cabecalho(pedido, logo);
			await ItensAsync(documento, pedido);
		}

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

	private void Cabecalho(PedidoImpresso pedido, XImage? logo)
	{
		const double y = Margem;
		const double coluna1 = Margem - 23;
		const double coluna2 = 313;
		var c = pedido.Carrinho;

		if (logo is not null)
			_gfx.DrawImage(logo, coluna1, y - 35, 100, 37);

		Escrever(_texto("PdfTituloRelatorioPedidos"), false, 12, coluna1, y - 10, Largura, Lado.Centro);
		Escrever("AFV Pegada", true, 7, Margem + 489, y - 7);
		Escrever($"{_texto("LoginLblVersao")}: {_dados.Versao}", false, 7, Margem + 487, y + 3);
		Escrever($"{_texto("PdfLblData")} {Data(c.DataEmissao)}", false, 7, Margem + 470, y + 13);
		Escrever($"{_texto("PdfLblTelefone")}: (51) 3393-2700", true, 6.5, coluna1, y + 5, 100, Lado.Centro);
		Escrever("www.pegada.com.br", true, 6.5, coluna1, y + 13, 100, Lado.Centro);
		Linha(Margem - 30, Largura - 23, y + 25, 1, CinzaEscuro);

		var numero = string.IsNullOrEmpty(c.CodPedido) || c.CodPedido == c.CodCarrinho
			? $"{_texto("PdfLblPedido")} AFV: {c.CodCarrinho}"
			: $"{_texto("PdfLblPedido")}: {c.CodPedido}      {_texto("PdfLblPedido")} AFV: {c.CodCarrinho}";
		string[] esquerda =
		[
			numero,
			$"{_texto("PdfLblRepresentante")}: {c.Representante}",
			$"{_texto("PdfLblTelefone")} {_texto("PdfLblRepresentante")}: {c.TelefoneRep}",
			$"{_texto("PdfLblTipo")}: {c.TipoPedido}",
			$"{_texto("PdfLblEmissao")}: {Data(c.DataEmissao)}",
			$"{_texto("PdfLblFaturamento")}: {Data(c.DataEntrega)}",
			$"{_texto("PdfLblEmail")}: {c.Email}",
		];
		string[] direita =
		[
			$"{_texto("PdfLblCondPgto")} {c.CondicaoPagamento}",
			$"{_texto("PdfLblFatAntecipado")}: {_texto(c.AceitaFaturamentoAntecipado == "2" ? "PegCadClienteBtnSim" : "PegCadClienteBtnNao")}",
			$"{_texto("PdfLblSituacao")}: {c.Situacao}",
			$"{_texto("PdfLblSemanaFaturamento")}: {c.SemanaFaturamento}",
			$"{_texto("PdfLblBonificacao")}: {c.DiasBonificacao}",
			$"{_texto("PdfLblOrdemCompra")}: {c.OrdemCompra}",
		];
		for (var i = 0; i < esquerda.Length; i++)
			Escrever(esquerda[i], false, 7, coluna1, y + 34 + i * 10);
		for (var i = 0; i < direita.Length; i++)
			Escrever(direita[i], false, 7, coluna2, y + 34 + i * 10);

		var cnpj = c.CNPJ ?? string.Empty;
		if (cnpj.Length == 14)
			cnpj = $"{cnpj[..2]}.{cnpj[2..5]}.{cnpj[5..8]}/{cnpj[8..12]}-{cnpj[12..]}";
		var razaoSocial = (c.RazaoSocial ?? string.Empty).Replace("\t", string.Empty).Replace("\n", string.Empty);
		var endereco = pedido.Endereco;
		var cidade = string.IsNullOrEmpty(endereco?.UF) ? endereco?.Cidade : $"{endereco.Cidade}, {endereco.UF}";

		Escrever($"{_texto("PdfLblCliente")}: {razaoSocial} - {cnpj}", false, 7, coluna1, y + 114);
		Escrever($"{_texto("PdfLblTelefone")} {_texto("PdfLblCliente")}: {endereco?.Telefone}", false, 7, coluna1, y + 124);
		EscreverQuebrado($"{_texto("PdfLblEndereco")}: {endereco?.Endereco}", coluna1, y + 134, 200, 1);
		Escrever($"{_texto("PdfLblCidade")}: {cidade}", false, 7, coluna2, y + 124);
		// "Bairro::" sai com os dois-pontos repetidos, como no PegadaIOS.
		Escrever($"{_texto("PdfLblBairro")}:: {endereco?.Bairro}", false, 7, coluna2, y + 134);
	}

	private static string Data(DateTime? data) => data?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty;

	/// <summary>"Por:" sai em branco, como no PegadaIOS. Os vaos equivalem aos espacos do texto original.</summary>
	private void Rodape()
	{
		const double espaco = 2.37;
		var x = Margem;
		Parte($"{_texto("PdfLblDesenvolvidoPor")} Intermidia", 22);
		Parte($"{_texto("SelecaoClienteRelatorioEmitidoEm")}: {Data(DateTime.Now)}", 22);
		Parte(_texto("PdfLblPor"), 15);
		Parte($"{_texto("LoginLblVersao")}: {_dados.Versao}", 0);

		void Parte(string texto, int espacos)
		{
			Escrever(texto, false, 7, x, Altura - 30);
			x += Medir(texto, false, 7) + espacos * espaco;
		}
	}

	// ------------------------------------------------------------------ Itens

	private async Task ItensAsync(PdfDocument documento, PedidoImpresso pedido)
	{
		const double inicio = Margem + 132;
		TitulosColunas(inicio + 18);

		// O tipo de pedido 7 sai na ordem do codigo do produto; os demais, na de inclusao.
		var itens = pedido.Carrinho.CodTipoPedido == "7"
			? pedido.Itens.OrderBy(i => i.CodProduto, StringComparer.Ordinal).ToList()
			: pedido.Itens.OrderBy(i => i.CodItemCarrinho).ToList();
		var moeda = itens.Select(i => i.Moeda).FirstOrDefault(m => !string.IsNullOrEmpty(m)) ?? "R$";

		var y = inicio + 45;
		for (var i = 0; i < itens.Count; i++)
		{
			if (Margem + 115 + y + 10 > Altura)
			{
				NovaPagina(documento);
				y = Margem;
			}

			Item(itens[i], i + 1, moeda, await ObterFotoAsync(itens[i].CodProdutoFoto), y);
			if (pedido.Grades.TryGetValue(itens[i].CodItemCarrinho, out var grade))
				Grade(grade, y);
			Linha(Margem - 30, Largura - 23, y + 74, 2, Cinza);
			y += AlturaItem;
		}

		Escrever($"{_texto("PdfLblQtdTotal")} {itens.Sum(i => i.QtdTotalNaCaixa)}", true, 9, Margem + 330, y + 5, 200, Lado.Direita);
		Escrever($"{_texto("PdfLblValorTotal")}: {Valor(moeda, itens.Sum(i => i.ValorTotal))}", true, 9, Margem + 330, y + 35, 200, Lado.Direita);
		Escrever($"{_texto("PdfLblValorTotalLiquido")}: {Valor(moeda, itens.Sum(i => i.ValorTotalLiquido))}", true, 9, Margem + 330, y + 50, 200, Lado.Direita);
	}

	private void TitulosColunas(double y)
	{
		(double Largura, string Texto)[] colunas =
		[
			(55, _texto("PdfColImagem")), (25, _texto("PdfColItem")), (135, _texto("PdfColDescricao")), (25, _texto("PdfColCxs")),
			(28, _texto("PdfColQtd")), (42, "Mark.Apl."), (42, _texto("PdfColPreco")), (45, _texto("PdfColPrecoLiq")),
			(37, _texto("PdfColPvl")), (30, "QT"), (65, _texto("PdfColValorTotal")),
		];

		var x = Margem - 27;
		foreach (var (largura, texto) in colunas)
		{
			CaixaCinza(x, y, largura, 20);
			Escrever(texto, false, 8, x, y + 5, largura, Lado.Centro, Branco);
			x += largura + Espaco;
		}
	}

	private void Item(ItemCarrinho item, int indice, string moeda, XImage? foto, double y)
	{
		const double imagemX = Margem - 25;
		const double itemX = imagemX + 57;
		const double descricaoX = itemX + 31;
		const double caixasX = descricaoX + 139;
		const double qtdX = caixasX + 28;
		const double markupX = qtdX + 29;
		const double precoX = markupX + 44;
		const double liquidoX = precoX + 51;
		const double pvlX = liquidoX + 46;
		const double paresX = pvlX + 43;
		const double totalX = paresX + 29;

		if (foto is not null)
			_gfx.DrawImage(foto, imagemX, y, 50, 50);
		Link(_texto("PdfLblBaixarImagem"), $"https://www.pegada.com.br/uploadimagens/{item.CodProduto.Replace(" ", string.Empty)}.jpg", imagemX, y + 54, 60);

		var descricao = string.IsNullOrEmpty(item.DescricaoCompleta) ? item.Descricao : item.DescricaoCompleta;
		Escrever(Inteiro(indice), false, 7, itemX, y, 25, Lado.Centro);
		EscreverQuebrado($"{item.CodModelo} - {descricao}", descricaoX, y, 135, 5);
		Escrever(Inteiro(item.QtdCaixa), false, 7, caixasX, y, 25, Lado.Centro);
		Escrever(Inteiro(item.QtdTotal), false, 7, qtdX, y, 28, Lado.Centro);
		Escrever(item.Markup > 0 ? item.Markup.Value.ToString("N2", FormatoCarrinho.PtBr) : null, false, 7, markupX, y, 42, Lado.Centro);
		Escrever(Valor(moeda, item.ValorUnitario), false, 7, precoX, y, 42, Lado.Direita);
		Escrever(Valor(moeda, item.ValorUnitarioLiquido), false, 7, liquidoX, y, 42, Lado.Direita);
		Escrever(Valor(moeda, item.PrecoPVL ?? 0), false, 7, pvlX, y, 37, Lado.Direita);
		Escrever(Inteiro(item.QtdTotalNaCaixa), false, 7, paresX, y, 30, Lado.Centro);
		Escrever(Valor(moeda, item.ValorTotal), false, 7, totalX, y, 64, Lado.Direita);
		Descontos(item, y);
	}

	private void Descontos(ItemCarrinho item, double y)
	{
		const double m = 130;
		decimal[] percentuais = [item.PercDesc1, item.PercDesc2, item.PercDesc3, item.PercDesc4, item.PercDesc5];
		if (percentuais.All(p => p <= 0))
			return;

		Escrever(_texto("PdfLblDescontos"), true, 6.5, m - 18, y + 30, 40, Lado.Centro);
		(string Rotulo, double X, double XValor)[] niveis =
		[
			($"% {_texto("PdfLblFinanceiro")}", m - 18, m), ("% Nível2", m + 32, m + 49), ("% Nível3", m + 77, m + 95),
			("% Nível4", m + 122, m + 140), ("% Nível5", m + 167, m + 185),
		];
		for (var i = 0; i < niveis.Length; i++)
		{
			Escrever(niveis[i].Rotulo, true, 6.5, niveis[i].X, y + 40, 50, Lado.Centro);
			Escrever(percentuais[i].ToString("0.############", CultureInfo.InvariantCulture), false, 7, niveis[i].XValor, y + 52, 20, Lado.Centro);
		}

		Escrever("% Total", true, 6.5, m + 212, y + 40, 50, Lado.Centro);
		Escrever(CarrinhoTelaService.Compor(percentuais).ToString("N2", FormatoCarrinho.PtBr), false, 7, m + 220, y + 52, 35, Lado.Centro);
	}

	/// <summary>So os tamanhos pedidos. Para o cliente estrangeiro, o tamanho brasileiro em cima e o do pais embaixo.</summary>
	private void Grade(IReadOnlyList<GradeTamanho> todos, double y)
	{
		var pedidos = todos.Where(g => g.Qtd > 0).ToList();
		if (pedidos.Count == 0)
			return;

		double largura = pedidos.Count > 7 ? 18 : 23;
		var x = Margem + 345;
		if (todos.All(g => string.IsNullOrEmpty(g.DescricaoOriginal)))
		{
			foreach (var tamanho in pedidos)
				Coluna((y + 31, string.IsNullOrEmpty(tamanho.Descricao) ? tamanho.CodDerivacao : tamanho.Descricao), (y + 47, Inteiro(tamanho.Qtd)));
			return;
		}

		var temPais = !string.IsNullOrWhiteSpace(todos[0].Descricao);
		if (temPais)
			Coluna((y + 31, "BR"), (y + 46, "EX"));
		else
			Coluna((y + 31, "BR"));
		foreach (var tamanho in pedidos)
		{
			if (temPais)
				Coluna((y + 31, tamanho.DescricaoOriginal), (y + 46, tamanho.Descricao), (y + 61, Inteiro(tamanho.Qtd)));
			else
				Coluna((y + 31, tamanho.DescricaoOriginal), (y + 46, Inteiro(tamanho.Qtd)));
		}

		void Coluna(params (double Y, string? Texto)[] celulas)
		{
			foreach (var (yCelula, texto) in celulas)
			{
				CaixaCinza(x, yCelula, largura, 10);
				Escrever(texto, true, 6, x, yCelula + 2, largura, Lado.Centro, Branco);
			}

			x += largura + Espaco;
		}
	}

	private static string Inteiro(int valor) => valor.ToString(CultureInfo.InvariantCulture);

	private static string Valor(string moeda, decimal valor) => $"{moeda} {valor.ToString("N2", FormatoCarrinho.PtBr)}";

	/// <summary>A mesma foto repetida em varios itens e gravada uma vez so no PDF.</summary>
	private async Task<XImage?> ObterFotoAsync(string? codProdutoFoto)
	{
		var codigo = codProdutoFoto ?? string.Empty;
		if (!_fotos.TryGetValue(codigo, out var foto))
			_fotos[codigo] = foto = codigo.Length == 0 ? null : RecursoPdf.CriarImagem(await _dados.BuscarFotoAsync(codigo));
		if (foto is not null)
			return foto;

		if (!_fotos.TryGetValue(RecursoPdf.ImagemNaoDisponivel, out var semFoto))
			_fotos[RecursoPdf.ImagemNaoDisponivel] = semFoto = RecursoPdf.CriarImagem(RecursoPdf.Ler(RecursoPdf.ImagemNaoDisponivel));
		return semFoto;
	}

	// ------------------------------------------------------------------ Desenho

	private void CaixaCinza(double x, double y, double largura, double altura) =>
		_gfx.DrawRectangle(Cinza, x - 1, y - 1, largura + 2, altura + 2);

	private void Linha(double x1, double x2, double y, double espessura, XBrush cor) =>
		_gfx.DrawRectangle(cor, x1, y - espessura / 2, x2 - x1, espessura);

	private XFont Fonte(bool negrito, double tamanho)
	{
		if (!_fontes.TryGetValue((negrito, tamanho), out var fonte))
			_fontes[(negrito, tamanho)] = fonte = new XFont(FonteRoboto.Familia, tamanho, negrito ? XFontStyleEx.Bold : XFontStyleEx.Regular);
		return fonte;
	}

	/// <summary>A Roboto e mais estreita que a fonte do original: esticada, o texto ocupa a mesma largura.</summary>
	private static double Escala(bool negrito, double tamanho) => negrito ? 1 : tamanho >= 12 ? 1.045 : 1.08;

	private double Medir(string texto, bool negrito, double tamanho) =>
		_gfx.MeasureString(texto, Fonte(negrito, tamanho)).Width * Escala(negrito, tamanho);

	/// <summary>Uma linha de texto; y e o topo dela, como no drawInRect do iOS.</summary>
	private void Escrever(string? texto, bool negrito, double tamanho, double x, double y, double largura = 0, Lado lado = Lado.Esquerda, XBrush? cor = null)
	{
		if (string.IsNullOrEmpty(texto))
			return;

		if (lado != Lado.Esquerda)
			x += (largura - Medir(texto, negrito, tamanho)) / (lado == Lado.Centro ? 2 : 1);

		var escala = Escala(negrito, tamanho);
		var estado = _gfx.Save();
		_gfx.ScaleTransform(escala, 1);
		_gfx.DrawString(texto, Fonte(negrito, tamanho), cor ?? Preto, x / escala, y + tamanho * (negrito ? 0.905 : 0.95), XStringFormats.BaseLineLeft);
		_gfx.Restore(estado);
	}

	private void EscreverQuebrado(string texto, double x, double y, double largura, int linhas)
	{
		foreach (var linha in Quebrar(texto, largura).Take(linhas))
		{
			Escrever(linha, false, 7, x, y);
			y += 7 * EntreLinhas;
		}
	}

	private IEnumerable<string> Quebrar(string texto, double largura)
	{
		var linha = string.Empty;
		foreach (var palavra in texto.Split(' ', StringSplitOptions.RemoveEmptyEntries))
		{
			var maior = linha.Length == 0 ? palavra : $"{linha} {palavra}";
			if (linha.Length > 0 && Medir(maior, false, 7) > largura)
			{
				yield return linha;
				maior = palavra;
			}

			linha = maior;
		}

		if (linha.Length > 0)
			yield return linha;
	}

	/// <summary>Texto azul sublinhado, centralizado e quebrado por palavra, que abre o endereco.</summary>
	private void Link(string texto, string endereco, double x, double y, double largura)
	{
		foreach (var linha in Quebrar(texto, largura).Take(2))
		{
			var ocupado = Medir(linha, false, 7);
			var inicio = x + (largura - ocupado) / 2;
			Escrever(linha, false, 7, inicio, y, cor: Azul);
			Linha(inicio, inicio + ocupado, y + 7 * 0.95 + 7d / 3, 7d / 15, Azul);

			var area = _gfx.Transformer.WorldToDefaultPage(new XRect(inicio, y, ocupado, 7 * EntreLinhas));
			_pagina.AddWebLink(new PdfRectangle(area), endereco);
			y += 7 * EntreLinhas;
		}
	}
}
