#if IOS
using Foundation;
using PdfKit;
using UIKit;
#endif

namespace PegadaMVM.Services.Pdf;

/// <summary>Mostra um PDF gerado: dentro do app no iPad, no visualizador do sistema nas demais plataformas.</summary>
public static class VisualizadorPdf
{
#if IOS
	public static Task AbrirAsync(string arquivo)
	{
		var raiz = Platform.GetCurrentUIViewController();
		while (raiz?.PresentedViewController is { } acima)
			raiz = acima;

		raiz?.PresentViewController(
			new UINavigationController(new TelaPdf(arquivo)) { ModalPresentationStyle = UIModalPresentationStyle.FullScreen }, true, null);
		return Task.CompletedTask;
	}

	/// <summary>
	/// PDFKit em vez do QuickLook: num relatorio de ~600 paginas o QuickLook derrubava o iPad por memoria (visto no
	/// PegadaMV); aqui so as paginas visiveis sao desenhadas.
	/// </summary>
	private sealed class TelaPdf : UIViewController
	{
		private readonly string _arquivo;

		public TelaPdf(string arquivo)
		{
			_arquivo = arquivo;
			Title = Path.GetFileName(arquivo);
		}

		public override void ViewDidLoad()
		{
			base.ViewDidLoad();
			View!.BackgroundColor = UIColor.SystemGray6;

			var url = NSUrl.FromFilename(_arquivo);
			View.AddSubview(new PdfView(View.Bounds)
			{
				AutoresizingMask = UIViewAutoresizing.FlexibleDimensions,
				DisplayMode = PdfDisplayMode.SinglePageContinuous,
				DisplayDirection = PdfDisplayDirection.Vertical,
				DisplaysPageBreaks = true,
				AutoScales = true,
				BackgroundColor = UIColor.SystemGray6,
				Document = new PdfDocument(url),
			});

			NavigationItem.LeftBarButtonItem = new UIBarButtonItem(UIBarButtonSystemItem.Done, (_, _) => DismissViewController(true, null));
			NavigationItem.RightBarButtonItem = new UIBarButtonItem(UIBarButtonSystemItem.Action, (_, _) => Compartilhar(url));
		}

		private void Compartilhar(NSUrl url)
		{
			var atividade = new UIActivityViewController([url], null);
			if (atividade.PopoverPresentationController is { } balao)
				balao.BarButtonItem = NavigationItem.RightBarButtonItem!;
			PresentViewController(atividade, true, null);
		}
	}
#else
	public static Task AbrirAsync(string arquivo) =>
		Launcher.Default.OpenAsync(new OpenFileRequest(Path.GetFileName(arquivo), new ReadOnlyFile(arquivo)));
#endif
}
