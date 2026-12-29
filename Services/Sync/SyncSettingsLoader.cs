namespace PegadaMVM.Services.Sync;

/// <summary>
/// Preenche SyncSettings.BaseUrl a partir da AFV_PARAMETRO_SINCRONIZACAO (chave DOWNLOADURL)
/// na primeira vez que for preciso falar com o servidor - mesma ideia do app Xamarin de
/// referencia (LoginPageViewModel monta Utils.Settings.DownloadUrl a partir do parametro
/// ParametrosSistema.DOWNLOADURL se ainda nao estiver setado). So carrega uma vez por processo.
/// </summary>
public class SyncSettingsLoader
{
	private const string ChaveDownloadUrl = "DOWNLOADURL";

	private readonly SyncSettings _settings;
	private readonly ParametroSincronizacaoStore _parametros;
	private bool _carregado;

	public SyncSettingsLoader(SyncSettings settings, ParametroSincronizacaoStore parametros)
	{
		_settings = settings;
		_parametros = parametros;
	}

	public async Task GarantirCarregadoAsync()
	{
		if (_carregado)
			return;

		if (!_settings.TemBaseUrlConfigurada)
		{
			var downloadUrl = await _parametros.ObterValorAsync(ChaveDownloadUrl);
			if (!string.IsNullOrWhiteSpace(downloadUrl))
				_settings.BaseUrl = downloadUrl;
		}

		_carregado = true;
	}
}
