#if IOS
using CoreGraphics;
using Foundation;
using ImageIO;
using UIKit;
#endif

namespace PegadaMVM.Services;

/// <summary>
/// Reduz a foto antes de ir para o card. A foto inteira ocuparia varios MB decodificada, e a grade
/// mostra dezenas ao mesmo tempo.
/// </summary>
public static class MiniaturaFoto
{
	/// <summary>Onde nao ha reducao nativa (Android/Windows), ou se a foto nao puder ser lida, devolve a original.</summary>
	public static byte[] Reduzir(byte[] foto, int maiorLado)
	{
#if IOS
		using var dados = NSData.FromArray(foto);
		using var origem = CGImageSource.FromData(dados);
		using var reduzida = origem?.CreateThumbnail(0, new CGImageThumbnailOptions
		{
			CreateThumbnailFromImageAlways = true,
			CreateThumbnailWithTransform = true,
			MaxPixelSize = maiorLado,
		});
		if (reduzida is null)
			return foto;

		using var imagem = UIImage.FromImage(reduzida);
		using var jpeg = imagem.AsJPEG(0.85f);
		return jpeg?.ToArray() ?? foto;
#else
		return foto;
#endif
	}
}
