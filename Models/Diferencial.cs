namespace PegadaMVM.Models;

/// <summary>Imagem de uma caracteristica (diferencial) do modelo. Sem imagem no banco, mostra a "nao disponivel".</summary>
public class Diferencial
{
	private const int LadoMiniatura = 220;

	public string CodCaracteristica { get; set; } = string.Empty;

	public byte[]? Imagem { get; set; }

	/// <summary>Reduzida: botao redondo e lista lateral.</summary>
	public ImageSource? Miniatura { get; private set; }

	public ImageSource Inteira => CriarFonte(Imagem);

	public void PrepararMiniatura() =>
		Miniatura = CriarFonte(Imagem is { Length: > 0 } ? Services.MiniaturaFoto.Reduzir(Imagem, LadoMiniatura) : null);

	private static ImageSource CriarFonte(byte[]? bytes) => bytes is { Length: > 0 }
		? ImageSource.FromStream(() => new MemoryStream(bytes))
		: ImageSource.FromFile("imagem_nao_disponivel.png");
}
