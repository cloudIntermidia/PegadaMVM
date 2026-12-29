using System.Security.Cryptography;
using System.Text;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>
/// Autenticacao - porte de LoginPageViewModel.Autenticar/BuscarUsuarioNoServidor (PegadaMV).
///
/// 1) Mesmo login da ultima entrada e usuario existe na base local: a senha e conferida so
///    localmente (SenhaCripto em MD5 quando houver, senao Senha), sem diferenciar maiusculas.
/// 2) Login diferente: entra pela base local se login e senha baterem; senao pergunta ao servidor.
/// 3) A base local so libera o app para o usuario que fez a ultima sincronizacao (CODUSUARIO).
///    Qualquer outro sincroniza antes, porque a carga e por usuario.
/// </summary>
public class UsuarioService
{
	private const string ChaveDataUltimaAtualizacao = "DATAULTIMAATUALIZACAO";
	private const string ChaveCodUsuario = "CODUSUARIO";
	private const string DataInicialPadrao = "2000-01-01T00:00:00";

	private readonly DatabaseService _databaseService;
	private readonly SyncApiClient _syncApiClient;
	private readonly SyncSettingsLoader _syncSettingsLoader;
	private readonly ParametroSincronizacaoStore _parametros;
	private readonly InstalacaoService _instalacaoService;

	public UsuarioService(
		DatabaseService databaseService,
		SyncApiClient syncApiClient,
		SyncSettingsLoader syncSettingsLoader,
		ParametroSincronizacaoStore parametros,
		InstalacaoService instalacaoService)
	{
		_databaseService = databaseService;
		_syncApiClient = syncApiClient;
		_syncSettingsLoader = syncSettingsLoader;
		_parametros = parametros;
		_instalacaoService = instalacaoService;
	}

	/// <summary>
	/// O usuario da ultima entrada, se existe na base local, tem a senha conferida so aqui: senha
	/// errada e recusa, sem perguntar ao servidor.
	/// </summary>
	public async Task<bool> SenhaEConferidaLocalmenteAsync(string login, string ultimoLogin) =>
		login == ultimoLogin && await _databaseService.BuscarUsuarioPorLoginAsync(login) is not null;

	/// <summary>Null = nao entrou pela base local (senha errada ou usuario desconhecido).</summary>
	public async Task<ResultadoAutenticacao?> AutenticarLocalAsync(string login, string senha, string ultimoLogin)
	{
		var usuario = await _databaseService.BuscarUsuarioPorLoginAsync(login);

		if (usuario is not null)
		{
			if (login == ultimoLogin)
			{
				if (!SenhaConfere(usuario, senha))
					return null;

				return new ResultadoAutenticacao(usuario, await DefinirDestinoAsync(usuario.CodUsuario));
			}

			// PRO_USUARIO_GET compara so com a Senha em texto; se nao bater, quem decide e o servidor.
			if (string.Equals(usuario.Senha, senha, StringComparison.OrdinalIgnoreCase))
				return new ResultadoAutenticacao(usuario, await DefinirDestinoAsync(usuario.CodUsuario));
		}

		return null;
	}

	/// <summary>Null = usuario e/ou senha invalidos.</summary>
	public async Task<ResultadoAutenticacao?> AutenticarNoServidorAsync(string login, string senha)
	{
		if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
			throw new SyncException($"{Traducao.Instancia["LoginMsgSemAcessoInternet"]}. {Traducao.Instancia["LoginMsgVerificarConexao"]}");

		await _syncSettingsLoader.GarantirCarregadoAsync();

		var (codUsuario, mensagem) = await _syncApiClient.AutenticarUsuarioAsync(login, senha);

		if (!string.IsNullOrWhiteSpace(mensagem))
		{
			// Erro de banco do servidor nao diz nada ao usuario - mesma troca do ServiceUtility.
			var erroDeBanco = mensagem.Contains("SQL SERVER", StringComparison.OrdinalIgnoreCase)
				|| mensagem.Contains("ORACLE", StringComparison.OrdinalIgnoreCase);
			throw new SyncException(erroDeBanco ? Traducao.Instancia["GlobalMsgErroConexaoBancoCliente"] : mensagem);
		}

		if (codUsuario == 0)
			return null;

		await _instalacaoService.RegistrarAsync(codUsuario);
		await _parametros.SalvarValorAsync(ChaveDataUltimaAtualizacao, DataInicialPadrao);

		// O PegadaMV ja grava CODUSUARIO aqui; neste app ele so muda quando a sincronizacao termina
		// (SyncService). Se o usuario cancelar, a base continua marcada como sendo de quem ela e.
		return new ResultadoAutenticacao(new Usuario { CodUsuario = codUsuario, Login = login, Nome = login }, DestinoLogin.Sincronizar);
	}

	private async Task<DestinoLogin> DefinirDestinoAsync(int codUsuario)
	{
		var ultimaSincronizacao = await _parametros.ObterSincronizacaoUsuarioAsync(codUsuario);
		var usuarioDaBase = await _parametros.ObterValorAsync(ChaveCodUsuario);

		if (ultimaSincronizacao is null || usuarioDaBase != codUsuario.ToString())
			return DestinoLogin.Sincronizar;

		return await PassouDoTempoLimiteAsync(ultimaSincronizacao.Value) ? DestinoLogin.SincronizarPorTempoLimite : DestinoLogin.Entrar;
	}

	/// <summary>ServiceUtility.UsuarioPrecisaSincronizar: sem QTDDIASSINCRONIZACAO configurado nao ha limite.</summary>
	private async Task<bool> PassouDoTempoLimiteAsync(DateTime ultimaSincronizacao)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("USU_QTD_DIAS_SINCRONIZACAO_GET", "Query");
		var valor = await conexao.ExecuteScalarAsync<string>(sql, parametros);

		return int.TryParse(valor, out var dias) && (DateTime.Now.Date - ultimaSincronizacao.Date).Days > dias;
	}

	private static bool SenhaConfere(Usuario usuario, string senha)
	{
		if (string.IsNullOrEmpty(usuario.SenhaCripto))
			return string.Equals(usuario.Senha, senha, StringComparison.OrdinalIgnoreCase);

		// O hash nao permite comparar sem diferenciar maiusculas: testa como digitada, toda em
		// maiuscula e toda em minuscula (Session.SenhaLoginIgnoraMaiusculas).
		return new[] { senha, senha.ToUpperInvariant(), senha.ToLowerInvariant() }
			.Any(s => string.Equals(GerarHash(s), usuario.SenhaCripto, StringComparison.OrdinalIgnoreCase));
	}

	// MD5 e o formato de TBT_USUARIO.SenhaCripto, definido pelo servidor.
	private static string GerarHash(string senha) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(senha)));
}
