using System.Net;
using System.Net.Http;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using PegadaMVM.Data;
using PegadaMVM.Services;
using PegadaMVM.Services.Sync;
using PegadaMVM.ViewModels;
using PegadaMVM.Views;
using PegadaMVM.Views.Shared;

namespace PegadaMVM;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.ConfigureFonts(fonts =>
			{
				// RobotoNormalFont do PegadaMV (App.xaml).
				fonts.AddFont("Roboto-Regular.ttf", "RobotoRegular");
				fonts.AddFont("Roboto-Bold.ttf", "RobotoBold");
			})
			.ConfigureMauiHandlers(handlers =>
			{
#if IOS
				// UIButton do iOS trunca o texto numa linha so por padrao - a barra de niveis do
				// Catalogo usa "\n" no texto do botao pra mostrar o nome do nivel embaixo do valor
				// selecionado (ex: "Genero\nFEMININO", igual ao app Xamarin de referencia) e sem
				// isso a segunda linha nunca aparecia. Aplicado a todos os Button do app - nao
				// muda nada pros que ja sao uma linha so (Lines=0 so remove o limite).
				Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping("PermiteTextoMultilinha", (handler, view) =>
				{
					handler.PlatformView.TitleLabel.Lines = 0;
					handler.PlatformView.TitleLabel.LineBreakMode = UIKit.UILineBreakMode.WordWrap;
					handler.PlatformView.TitleLabel.TextAlignment = UIKit.UITextAlignment.Center;
				});

				// EntryNoBorderEffects do PegadaMV - so nos campos que usam EntrySemBorda.
				Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("SemBorda", (handler, view) =>
				{
					if (view is Controls.EntrySemBorda)
						handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
				});

				Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping("FonteAjustavel", (handler, view) =>
				{
					if (view is not Controls.RotuloAjustavel)
						return;

					handler.PlatformView.AdjustsFontSizeToFitWidth = true;
					handler.PlatformView.MinimumScaleFactor = 0.5f;
				});
#endif
			});

		// Infra: apenas o que a tela de Login e a area logada (MainTabsPage) precisam por
		// enquanto (banco local, autenticacao, sessao). Conforme novas telas forem
		// implementadas, novos servicos entram aqui.
		builder.Services.AddSingleton<DatabaseService>();
		builder.Services.AddSingleton<UsuarioService>();
		builder.Services.AddSingleton<SessaoService>();
		builder.Services.AddSingleton<ManutencaoLocalService>();
		builder.Services.AddSingleton<BackupService>();
		builder.Services.AddSingleton<InstalacaoService>();
		builder.Services.AddSingleton<AtualizacaoService>();
		builder.Services.AddSingleton<NivelService>();
		builder.Services.AddSingleton<CatalogoService>();
		builder.Services.AddSingleton<TabelaPrecoService>();
		builder.Services.AddSingleton<ConteudoNavegacaoService>();
		builder.Services.AddSingleton<AtendimentoService>();
		builder.Services.AddSingleton<ClienteService>();
		builder.Services.AddSingleton<CadastroClienteService>();
		builder.Services.AddSingleton<TransmissaoClienteService>();
		builder.Services.AddSingleton<MarketingService>();
		builder.Services.AddSingleton<CabecalhoService>();
		builder.Services.AddSingleton<CarrinhoService>();
		builder.Services.AddSingleton<ProntaEntregaService>();
		builder.Services.AddSingleton<ImagensRelatorioService>();
		builder.Services.AddSingleton<RelatorioProntaEntregaService>();
		builder.Services.AddSingleton<CarrinhoTelaService>();
		builder.Services.AddSingleton<EdicaoItemCarrinhoService>();
		builder.Services.AddSingleton<FechamentoService>();
		builder.Services.AddSingleton<ContatoService>();
		builder.Services.AddSingleton<TransmissaoPedidoService>();
		builder.Services.AddSingleton<PedidoService>();
		builder.Services.AddSingleton<TituloService>();
		builder.Services.AddSingleton<NotaFiscalService>();
		builder.Services.AddSingleton<PlanilhaPedidoService>();
		builder.Services.AddSingleton<RelatorioPedidoService>();
		builder.Services.AddSingleton<EmailPedidoService>();
		builder.Services.AddSingleton<RelatorioCatalogoService>();

		builder.Services.AddTransient<AppShell>();

		builder.Services.AddTransient<LoginViewModel>();
		builder.Services.AddTransient<LoginPage>();

		builder.Services.AddTransient<MainTabsViewModel>();
		builder.Services.AddTransient<MainTabsPage>();

		builder.Services.AddTransient<CatalogoViewModel>();
		builder.Services.AddTransient<CatalogoView>();

		builder.Services.AddTransient<CatalogoCombinacoesViewModel>();
		builder.Services.AddTransient<CatalogoCombinacoesView>();

		builder.Services.AddTransient<ProdutoDetalheViewModel>();
		builder.Services.AddTransient<ProdutoDetalheView>();

		builder.Services.AddTransient<ProntaEntregaViewModel>();
		builder.Services.AddTransient<ProntaEntregaView>();
		builder.Services.AddTransient<CarrinhoViewModel>();
		builder.Services.AddTransient<CarrinhoView>();

		builder.Services.AddTransient<PedidoViewModel>();
		builder.Services.AddTransient<PedidoView>();
		builder.Services.AddTransient<TitulosViewModel>();
		builder.Services.AddTransient<TitulosView>();
		builder.Services.AddTransient<NotasViewModel>();
		builder.Services.AddTransient<NotasView>();
		builder.Services.AddTransient<ClientesViewModel>();
		builder.Services.AddTransient<CadastroClienteView>();
		builder.Services.AddTransient<NegocioView>();

		builder.Services.AddTransient<NovoAtendimentoViewModel>();
		builder.Services.AddTransient<NovoAtendimentoView>();

		builder.Services.AddTransient<CadastroClienteNovoViewModel>();
		builder.Services.AddTransient<CadastroClienteNovoPage>();

		builder.Services.AddTransient<CadastroContatoViewModel>();
		builder.Services.AddTransient<CadastroContatoPage>();
		builder.Services.AddTransient<ContatoPopupPage>();

		builder.Services.AddTransient<ComunicacaoViewModel>();
		builder.Services.AddTransient<ComunicacaoView>();

		// Sincronizacao: motor generico (Services/Sync), nao depende de modelo de banco
		// fixo - as colunas de cada tabela vem do proprio servidor a cada bloco. HttpClient
		// e registrado como singleton UNICO e compartilhado (com compressao habilitada), em
		// vez de "new HttpClient()" a cada chamada. SyncSettings.BaseUrl comeca vazia de
		// proposito - preencha aqui (ou carregue de configuracao) com a URL do servidor
		// assim que houver um ambiente de teste:
		// builder.Services.AddSingleton(new SyncSettings { BaseUrl = "https://..." });
		builder.Services.AddSingleton(_ =>
		{
			var handler = new HttpClientHandler
			{
				AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
			};

			return new HttpClient(handler);
		});

		builder.Services.AddSingleton<SyncSettings>();
		builder.Services.AddSingleton<SyncApiClient>();
		builder.Services.AddSingleton<LocalSchemaManager>();
		builder.Services.AddSingleton<SyncTableRunner>();
		builder.Services.AddSingleton<SyncOrchestrator>();
		builder.Services.AddSingleton<ParametroSincronizacaoStore>();
		builder.Services.AddSingleton<SyncSettingsLoader>();
		builder.Services.AddSingleton<SyncService>();
		builder.Services.AddSingleton<FotoSyncEngine>();
		builder.Services.AddSingleton<FotoSyncService>();
		builder.Services.AddSingleton<MarketingDownloadService>();

		builder.Services.AddTransient<SincronizacaoViewModel>();
		builder.Services.AddTransient<SincronizacaoPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
