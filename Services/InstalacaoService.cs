using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using PegadaMVM.Idiomas;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>
/// Codigo de instalacao do aparelho (CODINSTALACAO). Como no PegadaMV, um codigo novo e pedido a
/// cada autenticacao feita no servidor. Ele compoe os codigos gerados offline
/// ("usuario.instalacao.N"), para dois aparelhos do mesmo usuario nunca gerarem o mesmo codigo.
/// </summary>
public class InstalacaoService
{
	private const string ChaveCodInstalacao = "CODINSTALACAO";
	private const int TamanhoMaximoNome = 29;

	private readonly SyncApiClient _syncApiClient;
	private readonly ParametroSincronizacaoStore _parametros;

	public InstalacaoService(SyncApiClient syncApiClient, ParametroSincronizacaoStore parametros)
	{
		_syncApiClient = syncApiClient;
		_parametros = parametros;
	}

	public async Task RegistrarAsync(int codUsuario)
	{
		var nome = DeviceInfo.Current.Name;
		if (nome.Length > TamanhoMaximoNome)
			nome = nome[..TamanhoMaximoNome];

		var (codInstalacao, mensagem) = await _syncApiClient.BuscarCodInstalacaoAsync(
			codUsuario, DeviceInfo.Current.Idiom.ToString(), nome, EnderecoIp());

		if (codInstalacao == 0)
			throw new SyncException($"{Traducao.Instancia["LoginMsgFalhaCriarCodigo"]}. {mensagem}");

		await _parametros.SalvarValorAsync(ChaveCodInstalacao, codInstalacao.ToString());
	}

	private static string EnderecoIp()
	{
		try
		{
			return NetworkInterface.GetAllNetworkInterfaces()
				.Where(i => i.OperationalStatus == OperationalStatus.Up)
				.OrderByDescending(i => i.Name == "en0")
				.SelectMany(i => i.GetIPProperties().UnicastAddresses)
				.Select(e => e.Address)
				.FirstOrDefault(e => e.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(e))
				?.ToString() ?? "0.0.0.0";
		}
		catch (Exception ex)
		{
			// O IP e so informativo no servidor: nao pode impedir o login.
			System.Diagnostics.Debug.WriteLine($"[InstalacaoService] Falha ao ler o IP: {ex.Message}");
			return "0.0.0.0";
		}
	}
}
