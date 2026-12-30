using PegadaMVM.Idiomas;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>
/// Aviso de versao nova - porte de UpdateUtility/ServiceUtility.TemVersaoNova (PegadaMV).
///
/// Versao e link sao proprios deste app, cadastrados no servidor (GetSyncParameter):
///   VERSAOSISTEMA_MVM - ultima versao publicada, ex: "1.2".
///   URLATUALIZACAO_MVM - link de instalacao, ex: "itms-services://?action=download-manifest&amp;url=...".
/// Os do PegadaMV (VERSAOSISTEMA_XAM e pegada/mvios/manifest.plist) sao do app Xamarin: usa-los aqui
/// mandaria instalar o outro app. Sem VERSAOSISTEMA_MVM cadastrado, nao ha aviso.
/// </summary>
public class AtualizacaoService
{
	private const string ChaveVersao = "VERSAOSISTEMA_MVM";
	private const string ChaveUrl = "URLATUALIZACAO_MVM";

	private readonly SyncApiClient _syncApiClient;
	private readonly SyncSettingsLoader _syncSettingsLoader;
	private readonly ParametroSincronizacaoStore _parametros;

	public AtualizacaoService(SyncApiClient syncApiClient, SyncSettingsLoader syncSettingsLoader, ParametroSincronizacaoStore parametros)
	{
		_syncApiClient = syncApiClient;
		_syncSettingsLoader = syncSettingsLoader;
		_parametros = parametros;
	}

	/// <summary>Versao publicada, se for mais nova que a instalada; senao null.</summary>
	public async Task<string?> BuscarVersaoNovaAsync()
	{
		if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
			return null;

		try
		{
			await _syncSettingsLoader.GarantirCarregadoAsync();
			var versaoServidor = (await _syncApiClient.BuscarParametroAsync(ChaveVersao))?.Trim();

			// O PegadaMV avisa quando as versoes sao diferentes; aqui so quando a do servidor e maior,
			// senao quem testa uma versao ainda nao publicada seria mandado de volta para a antiga.
			return Version.TryParse(versaoServidor, out var servidor)
				&& Version.TryParse(await _parametros.ObterVersaoSistemaAsync(), out var local) && servidor > local ? versaoServidor : null;
		}
		catch (SyncException ex)
		{
			// Falha so na checagem nao bloqueia: a operacao seguinte fala com o mesmo servidor e
			// mostra o erro dela.
			System.Diagnostics.Debug.WriteLine($"[AtualizacaoService] {ex.Message}");
			return null;
		}
	}

	public async Task AvisarEAbrirAsync(string versaoNova)
	{
		var textos = Traducao.Instancia;

		if (Application.Current?.Windows.Count > 0 && Application.Current.Windows[0].Page is { } pagina)
		{
			await pagina.DisplayAlert(
				textos["LoginTituloVersaoDesatualizada"],
				textos["LoginMsgNecessarioAtualizar"] + versaoNova,
				textos["LoginBtnAtualizar"]);
		}

		var url = await _syncApiClient.BuscarParametroAsync(ChaveUrl);
		if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "itms-services")
			await Launcher.Default.OpenAsync(uri);
	}
}
