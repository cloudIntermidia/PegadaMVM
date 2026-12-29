using System.Buffers.Binary;

namespace PegadaMVM.Models;

/// <summary>Foto em tamanho original, com a miniatura da coluna de fotos extras.</summary>
public class FotoDetalhe
{
	private const int LadoMiniatura = 240;

	public FotoDetalhe(byte[] bytes)
	{
		Fonte = ImageSource.FromStream(() => new MemoryStream(bytes));
		Miniatura = CriarMiniatura(bytes);
		Proporcao = LerProporcao(bytes);
	}

	public ImageSource Fonte { get; }

	public ImageSource Miniatura { get; }

	/// <summary>Largura dividida pela altura; zero quando o formato nao e JPEG nem PNG.</summary>
	public double Proporcao { get; }

	private static ImageSource CriarMiniatura(byte[] bytes)
	{
		var reduzida = Services.MiniaturaFoto.Reduzir(bytes, LadoMiniatura);
		return ImageSource.FromStream(() => new MemoryStream(reduzida));
	}

	/// <summary>Le so o cabecalho do arquivo, sem decodificar a imagem.</summary>
	private static double LerProporcao(ReadOnlySpan<byte> b)
	{
		if (b.Length > 24 && b[0] == 0x89 && b[1] == 'P')
			return Dividir(BinaryPrimitives.ReadInt32BigEndian(b[16..]), BinaryPrimitives.ReadInt32BigEndian(b[20..]));

		if (b.Length < 4 || b[0] != 0xFF || b[1] != 0xD8)
			return 0;

		// JPEG: percorre os blocos ate o SOF, que tem altura e largura.
		for (var i = 2; i + 9 < b.Length && b[i] == 0xFF;)
		{
			var marcador = b[i + 1];
			if (marcador is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
				return Dividir(BinaryPrimitives.ReadUInt16BigEndian(b[(i + 7)..]), BinaryPrimitives.ReadUInt16BigEndian(b[(i + 5)..]));

			i += 2 + BinaryPrimitives.ReadUInt16BigEndian(b[(i + 2)..]);
		}

		return 0;
	}

	private static double Dividir(int largura, int altura) => altura > 0 ? (double)largura / altura : 0;
}
