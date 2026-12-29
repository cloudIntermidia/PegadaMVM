using System.ComponentModel;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class ComunicacaoView : ContentView
{
	private const string PaginaVazia = "about:blank";

	private readonly ComunicacaoViewModel _viewModel;

	public ComunicacaoView(ComunicacaoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		_viewModel.PropertyChanged += AoMudar;

		// Fixos tambem no PegadaMV.
		segmentos.DefinirAbas("Marketing", "Facebook", "Instagram", "Youtube", "Site");
		segmentos.AbaSelecionada += segmento =>
		{
			PararVideo();
			_ = _viewModel.SelecionarSegmentoAsync(segmento);
		};

		Loaded += (_, _) => _viewModel.CarregarCommand.Execute(null);
		Unloaded += (_, _) => PararVideo();
	}

	/// <summary>Trocar de aba com um video aberto: sem isto o som continuaria.</summary>
	private void PararVideo()
	{
		if (_viewModel.Selecionado?.TipoArquivo is "VID" or "MOV")
			_viewModel.Selecionado = null;
	}

	private void AoMudar(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(ComunicacaoViewModel.Url):
				navegador.Source = string.IsNullOrWhiteSpace(_viewModel.Url) ? PaginaVazia : _viewModel.Url;
				break;
			case nameof(ComunicacaoViewModel.Arquivo):
				imagem.Source = _viewModel.IsImagem ? ImageSource.FromFile(_viewModel.Arquivo) : null;
				ExibirDocumento(_viewModel.IsDocumento ? _viewModel.Arquivo : null);
				break;
		}
	}

	private void ExibirDocumento(string? caminho)
	{
#if IOS
		// UrlWebViewSource nao le arquivo fora do pacote do app: precisa da permissao do LoadFileUrl.
		if (documento.Handler?.PlatformView is not WebKit.WKWebView web)
			return;

		if (caminho is null)
		{
			web.LoadRequest(new Foundation.NSUrlRequest(new Foundation.NSUrl(PaginaVazia)));
			return;
		}

		var arquivo = Foundation.NSUrl.FromFilename(caminho);
		web.LoadFileUrl(arquivo, arquivo);
#else
		documento.Source = caminho is null ? PaginaVazia : new Uri(caminho).AbsoluteUri;
#endif
	}
}
