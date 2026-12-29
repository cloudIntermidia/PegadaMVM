using PdfSharp.Drawing;
using PdfSharp.Fonts;

namespace PegadaMVM.Services.Pdf;

/// <summary>Fontes e imagens dos PDFs, embutidas no assembly para sairem iguais em todas as plataformas.</summary>
public static class RecursoPdf
{
	public const string Logo = "logo_cliente.png";
	public const string ImagemNaoDisponivel = "imagem_nao_disponivel.png";

	public static byte[] Ler(string nome)
	{
		using var origem = typeof(RecursoPdf).Assembly.GetManifestResourceStream($"Pdf.{nome}")
			?? throw new InvalidOperationException($"Recurso do PDF nao encontrado: {nome}. Confirme o EmbeddedResource no csproj.");
		using var memoria = new MemoryStream();
		origem.CopyTo(memoria);
		return memoria.ToArray();
	}

	/// <summary>Null se o formato nao puder ser lido: o PDF sai sem a imagem.</summary>
	public static XImage? CriarImagem(byte[]? bytes)
	{
		if (bytes is not { Length: > 0 })
			return null;

		try
		{
			return XImage.FromStream(new MemoryStream(bytes));
		}
		catch (Exception)
		{
			return null;
		}
	}
}

/// <summary>O PDFsharp nao enxerga as fontes do sistema no iOS/Android: usa a Roboto embutida.</summary>
public sealed class FonteRoboto : IFontResolver
{
	public const string Familia = "Roboto";

	public static void Registrar() => GlobalFontSettings.FontResolver ??= new FonteRoboto();

	public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
		new(isBold ? "Roboto-Bold.ttf" : "Roboto-Regular.ttf");

	public byte[] GetFont(string faceName) => RecursoPdf.Ler(faceName);
}
