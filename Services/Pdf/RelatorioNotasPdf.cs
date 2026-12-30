using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PegadaMVM.Models;

namespace PegadaMVM.Services.Pdf;

/// <summary>"Relatorio de notas" (NotasFiscaisPdf do PegadaMV): A4 em pe, uma linha por nota. Os textos nao sao traduzidos.</summary>
public sealed class RelatorioNotasPdf
{
	private const double LarguraPagina = 595;
	private const double AlturaPagina = 842;
	private const double Margem = 30;
	private const double Largura = LarguraPagina - 2 * Margem;
	private const double AlturaRodape = 20;
	private const double Fim = AlturaPagina - Margem - AlturaRodape;
	private const double Folga = 1.5;
	private const double AlturaLinha = 11.5;

	private sealed record Coluna(string Titulo, double Largura, XStringAlignment Alinhamento, Func<NotaFiscal, string?> Valor);

	private static readonly Coluna[] Colunas =
	[
		new("Nome", 145, XStringAlignment.Near, n => n.Cliente),
		new("CNPJ", 80, XStringAlignment.Near, n => CnpjHelper.Formatar(n.CNPJ)),
		new("Emissão", 45, XStringAlignment.Center, n => n.DataEmissao?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
		new("Empresa", 40, XStringAlignment.Center, n => n.CodEmpresa),
		new("Número", 55, XStringAlignment.Center, n => n.NumeroNF),
		new("Série", 28, XStringAlignment.Center, n => n.SerieNF),
		new("Situação", 50, XStringAlignment.Center, n => n.Situacao),
		new("Qtd", 25, XStringAlignment.Far, n => n.QtdTotal.ToString(FormatoCarrinho.PtBr)),
		new("Valor", 67, XStringAlignment.Far, n => $"R$ {n.ValorTotalTexto}"),
	];

	private static readonly XBrush Cinza = new XSolidBrush(XColor.FromArgb(128, 128, 128));
	private static readonly XPen Borda = new(XColors.Black, 0.5);

	private readonly ImpressaoNotas _dados;
	private readonly string _data = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
	private readonly XFont _titulo = new(FonteRoboto.Familia, 12);
	private readonly XFont _negrito = new(FonteRoboto.Familia, 7, XFontStyleEx.Bold);
	private readonly XFont _texto = new(FonteRoboto.Familia, 7);
	private readonly XFont _total = new(FonteRoboto.Familia, 9, XFontStyleEx.Bold);

	private XGraphics _gfx = null!;
	private double _y;

	private RelatorioNotasPdf(ImpressaoNotas dados) => _dados = dados;

	public static void Gerar(string arquivo, ImpressaoNotas dados)
	{
		FonteRoboto.Registrar();
		new RelatorioNotasPdf(dados).Desenhar(arquivo);
	}

	private void Desenhar(string arquivo)
	{
		using var documento = new PdfDocument();
		NovaPagina(documento);
		Cabecalho();
		TitulosDasColunas();

		foreach (var nota in _dados.Notas)
		{
			if (_y + AlturaLinha > Fim)
			{
				NovaPagina(documento);
				TitulosDasColunas();
			}

			Linha(c => c.Valor(nota), _texto, XBrushes.Black, null);
		}

		_y += 12;
		if (_y + 40 > Fim)
		{
			NovaPagina(documento);
			_y += 10;
		}

		var totais = TotaisNotas.De(_dados.Notas);
		Escrever($"Quantidade Total: {totais.Quantidade.ToString(FormatoCarrinho.PtBr)}", _total, Margem, _y, Largura, XStringAlignment.Far);
		Escrever($"Valor Total: R$ {totais.ValorTexto}", _total, Margem, _y + 16, Largura, XStringAlignment.Far);

		_gfx.Dispose();
		documento.Save(arquivo);
	}

	private void NovaPagina(PdfDocument documento)
	{
		_gfx?.Dispose();
		var pagina = documento.AddPage();
		pagina.Width = XUnit.FromPoint(LarguraPagina);
		pagina.Height = XUnit.FromPoint(AlturaPagina);
		_gfx = XGraphics.FromPdfPage(pagina);
		_y = Margem;
		Escrever($"Desenvolvido por Intermidia          Emitido em: {_data}          Por: {_dados.NomeUsuario}          Versão: {_dados.Versao}",
			_texto, Margem, Fim + 5, Largura);
	}

	/// <summary>So na primeira pagina.</summary>
	private void Cabecalho()
	{
		using (var logo = RecursoPdf.CriarImagem(_dados.Logo) ?? RecursoPdf.CriarImagem(RecursoPdf.Ler(RecursoPdf.Logo)))
		{
			if (logo is not null)
				_gfx.DrawImage(logo, Margem, Margem, Math.Min(110, 38d * logo.PixelWidth / logo.PixelHeight), 38);
		}

		const double direita = Margem + Largura - 100;
		Escrever("Relatório de notas", _titulo, Margem + 170, Margem + 24, 200);
		Escrever("AFV Pegada", _negrito, direita, Margem + 8, 100);
		Escrever($"Versão: {_dados.Versao}", _texto, direita, Margem + 18, 100);
		Escrever($"Data: {_data}", _texto, direita, Margem + 28, 100);
		_gfx.DrawLine(new XPen(XColors.DarkGray, 0.5), Margem, Margem + 44, Margem + Largura, Margem + 44);

		_y = Margem + 54;
		if (!_dados.FiltrouCliente || _dados.Notas.Count == 0)
			return;

		Escrever($"Cliente: {_dados.Notas[0].Cliente} - {CnpjHelper.Formatar(_dados.Notas[0].CNPJ)}", _texto, Margem, _y, Largura);
		_y += 14;
	}

	private void TitulosDasColunas() => Linha(c => c.Titulo, _negrito, XBrushes.White, Cinza);

	private void Linha(Func<Coluna, string?> valor, XFont fonte, XBrush cor, XBrush? fundo)
	{
		var x = Margem;
		foreach (var coluna in Colunas)
		{
			var celula = new XRect(x, _y, coluna.Largura, AlturaLinha);
			if (fundo is not null)
				_gfx.DrawRectangle(fundo, celula);
			_gfx.DrawRectangle(Borda, celula);

			// O texto que nao cabe e cortado: cada nota ocupa uma linha so.
			var estado = _gfx.Save();
			_gfx.IntersectClip(celula);
			_gfx.DrawString(valor(coluna) ?? string.Empty, fonte, cor, new XRect(x + Folga, _y, coluna.Largura - 2 * Folga, AlturaLinha),
				new XStringFormat { Alignment = fundo is null ? coluna.Alinhamento : XStringAlignment.Center, LineAlignment = XLineAlignment.Center });
			_gfx.Restore(estado);
			x += coluna.Largura;
		}

		_y += AlturaLinha;
	}

	private void Escrever(string texto, XFont fonte, double x, double y, double largura, XStringAlignment alinhamento = XStringAlignment.Near) =>
		_gfx.DrawString(texto, fonte, XBrushes.Black, new XRect(x, y, largura, 14), new XStringFormat { Alignment = alinhamento, LineAlignment = XLineAlignment.Near });
}
