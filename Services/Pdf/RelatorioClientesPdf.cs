using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PegadaMVM.Models;

namespace PegadaMVM.Services.Pdf;

/// <summary>Relacao dos clientes listados na Selecao de Cliente: A4 deitado, em tabela.</summary>
public static class RelatorioClientesPdf
{
	private const double Largura = 842;
	private const double Altura = 595;
	private const double Margem = 30;
	private const double Folga = 2;

	private static readonly double[] Colunas = [55, 200, 100, 110, 100, 200];
	private static readonly XPen Borda = new(XColors.Black, 0.5);
	private static readonly XBrush FundoTitulo = new XSolidBrush(XColor.FromArgb(224, 224, 224));

	/// <param name="texto">Traducao pela chave.</param>
	public static void Gerar(string arquivo, IReadOnlyList<Cliente> clientes, Func<string, string> texto)
	{
		FonteRoboto.Registrar();
		var fonteTitulo = new XFont(FonteRoboto.Familia, 16, XFontStyleEx.Bold);
		var fonteData = new XFont(FonteRoboto.Familia, 9);
		var fonteCabecalho = new XFont(FonteRoboto.Familia, 9, XFontStyleEx.Bold);
		var fonteLinha = new XFont(FonteRoboto.Familia, 8);

		using var documento = new PdfDocument();
		var gfx = NovaPagina(documento);
		gfx.DrawString(texto("SelecaoClienteRelatorioTitulo"), fonteTitulo, XBrushes.Black, Margem, Margem, XStringFormats.TopLeft);
		gfx.DrawString($"{texto("SelecaoClienteRelatorioEmitidoEm")} {DateTime.Now:dd/MM/yyyy HH:mm}   -   {texto("SelecaoClienteRelatorioTotal")}: {clientes.Count}",
			fonteData, XBrushes.Black, Margem, Margem + 22, XStringFormats.TopLeft);

		var y = Margem + 40;
		void Linha(XFont fonte, XBrush? fundo, params string?[] valores)
		{
			var celulas = valores.Select((v, i) => Quebrar(gfx, v ?? string.Empty, fonte, Colunas[i] - 2 * Folga)).ToList();
			var passo = fonte.GetHeight();
			var altura = celulas.Max(c => c.Count) * passo + 2 * Folga;
			if (y + altura > Altura - Margem)
			{
				gfx.Dispose();
				gfx = NovaPagina(documento);
				y = Margem;
			}

			var x = Margem;
			for (var i = 0; i < celulas.Count; i++)
			{
				if (fundo is not null)
					gfx.DrawRectangle(fundo, x, y, Colunas[i], altura);
				gfx.DrawRectangle(Borda, x, y, Colunas[i], altura);
				for (var n = 0; n < celulas[i].Count; n++)
					gfx.DrawString(celulas[i][n], fonte, XBrushes.Black, x + Folga, y + Folga + n * passo, XStringFormats.TopLeft);
				x += Colunas[i];
			}

			y += altura;
		}

		Linha(fonteCabecalho, FundoTitulo, texto("CarrinhoColItemCodigo"), texto("TitulosHeaderRazaoSocial"), texto("SelecaoClienteHeaderCNPJ"),
			texto("SelecaoClienteHeaderGrupo"), texto("SelecaoClienteHeaderCidadeUF"), texto("SelecaoClienteHeaderEndereco"));
		foreach (var c in clientes)
			Linha(fonteLinha, null, c.CodPessoaCliente, c.RazaoSocial, c.CNPJ, c.RedeCliente, c.Localidade, c.EnderecoPrincipalCompleto);

		gfx.Dispose();
		documento.Save(arquivo);
	}

	private static XGraphics NovaPagina(PdfDocument documento)
	{
		var pagina = documento.AddPage();
		pagina.Width = XUnit.FromPoint(Largura);
		pagina.Height = XUnit.FromPoint(Altura);
		return XGraphics.FromPdfPage(pagina);
	}

	private static List<string> Quebrar(XGraphics gfx, string texto, XFont fonte, double largura)
	{
		var linhas = new List<string> { string.Empty };
		foreach (var palavra in texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
		{
			var maior = linhas[^1].Length == 0 ? palavra : $"{linhas[^1]} {palavra}";
			if (linhas[^1].Length > 0 && gfx.MeasureString(maior, fonte).Width > largura)
				linhas.Add(palavra);
			else
				linhas[^1] = maior;
		}

		return linhas;
	}
}
