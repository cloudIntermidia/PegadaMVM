using Microsoft.Extensions.DependencyInjection;
using PegadaMVM.Views;

namespace PegadaMVM;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var shell = IPlatformApplication.Current!.Services.GetRequiredService<AppShell>();
		var janela = new Window(shell);
#if IOS
		janela.ModalPushed += (_, _) => AjustarRelogio(janela);
		janela.ModalPopped += (_, _) => AjustarRelogio(janela);
		janela.Activated += (_, _) => AjustarRelogio(janela);
		janela.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(Window.Page))
				AjustarRelogio(janela);
		};
#endif
		return janela;
	}

#if IOS
	/// <summary>Relogio branco sobre o azul do login e do cabecalho, tambem atras dos popups; escuro nas telas claras que cobrem tudo.</summary>
	private static void AjustarRelogio(Window janela)
	{
		var coberta = janela.Page?.Navigation.ModalStack.LastOrDefault(EhOpaca) ?? janela.Page;
		var branco = coberta is AppShell or LoginPage or MainTabsPage;
		CommunityToolkit.Maui.Core.Platform.StatusBar.SetStyle(branco
			? CommunityToolkit.Maui.Core.StatusBarStyle.LightContent
			: CommunityToolkit.Maui.Core.StatusBarStyle.DarkContent);
	}

	private static bool EhOpaca(Page pagina) => pagina.BackgroundColor is null or { Alpha: >= 1 };
#endif
}
