#if IOS
using AVFoundation;
using AVKit;
using Foundation;
#endif

namespace PegadaMVM.Services;

/// <summary>Video em tela cheia. No iPad usa o reprodutor do sistema; nas demais plataformas, o aplicativo padrao.</summary>
public static class ReprodutorVideo
{
	public static async Task AbrirAsync(string caminho)
	{
#if IOS
		var tela = Platform.GetCurrentUIViewController() ?? throw new InvalidOperationException("Sem tela para o video.");
		var reprodutor = new AVPlayer(NSUrl.FromFilename(caminho));
		await tela.PresentViewControllerAsync(new AVPlayerViewController { Player = reprodutor }, true);
		reprodutor.Play();
#else
		if (!await Launcher.Default.OpenAsync(new OpenFileRequest(Path.GetFileName(caminho), new ReadOnlyFile(caminho))))
			throw new InvalidOperationException("Nenhum aplicativo abre o video.");
#endif
	}
}
