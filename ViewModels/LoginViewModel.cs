using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using PegadaMVM.Idiomas;
using PegadaMVM.Services;
using PegadaMVM.Services.Sync;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Tela de Login - porte de LoginPageViewModel (PegadaMV). As regras de autenticacao ficam em UsuarioService.</summary>
public partial class LoginViewModel : BaseViewModel
{
	private const string NomeApp = "Pegada";
	private const string ChaveVersaoSistema = "VERSAOSISTEMA_XAM";

	/// <summary>
	/// Login e senha do ultimo usuario que entrou, pra pre-preencher a tela na proxima
	/// abertura do app. Diferente do app Xamarin de referencia (que so guarda o Login, em
	/// preferencia simples do dispositivo - ver Utils.Settings.Login - e nunca a senha): aqui
	/// os dois sao guardados, a pedido.
	///
	/// Senha deveria ir pro SecureStorage (Keychain, criptografado) em vez de Preferences puro -
	/// tentei, mas SecureStorage no iOS exige a entitlement de Keychain, que por sua vez exige
	/// uma identidade de assinatura Apple configurada no Xcode (conta Apple ID), e esta maquina
	/// nao tem uma configurada - nao e algo resolvivel so editando arquivo do projeto. Por ora
	/// os dois ficam em Preferences comum (sem criptografia). Revisar quando houver conta Apple
	/// configurada.
	/// </summary>
	private const string ChavePreferenciaLogin = "UltimoLogin";
	private const string ChavePreferenciaSenha = "UltimaSenha";

	private readonly UsuarioService _usuarioService;
	private readonly SessaoService _sessaoService;
	private readonly ManutencaoLocalService _manutencaoLocalService;
	private readonly BackupService _backupService;
	private readonly AtualizacaoService _atualizacaoService;
	private readonly ParametroSincronizacaoStore _parametros;
	private readonly IServiceProvider _serviceProvider;

	[ObservableProperty]
	private string login = string.Empty;

	[ObservableProperty]
	private string senha = string.Empty;

	/// <summary>Texto do aviso de espera (UserDialogs.ShowLoading no PegadaMV). Vazio = escondido.</summary>
	[ObservableProperty]
	private string mensagemCarregando = string.Empty;

	/// <summary>Numero da versao, vindo de AFV_PARAMETRO_SINCRONIZACAO (mesma fonte do PegadaMV).</summary>
	[ObservableProperty]
	private string numeroVersao = string.Empty;

	[ObservableProperty]
	private bool logVisivel;

	[ObservableProperty]
	private string conteudoLog = string.Empty;

	public LoginViewModel(
		UsuarioService usuarioService,
		SessaoService sessaoService,
		ManutencaoLocalService manutencaoLocalService,
		BackupService backupService,
		AtualizacaoService atualizacaoService,
		ParametroSincronizacaoStore parametros,
		IServiceProvider serviceProvider)
	{
		_usuarioService = usuarioService;
		_sessaoService = sessaoService;
		_manutencaoLocalService = manutencaoLocalService;
		_backupService = backupService;
		_atualizacaoService = atualizacaoService;
		_parametros = parametros;
		_serviceProvider = serviceProvider;
		Title = "Login";
	}

	private static Traducao Textos => Traducao.Instancia;

	public bool IdiomaEnSelecionado => Textos.Idioma == "en";
	public bool IdiomaPtSelecionado => Textos.Idioma == "pt";
	public bool IdiomaEsSelecionado => Textos.Idioma == "es";

	private static Page? PaginaAtual =>
		Application.Current?.Windows.Count > 0 ? Application.Current.Windows[0].Page : null;

	private static Task AvisarAsync(string mensagem, string titulo = NomeApp, string botao = "OK") =>
		PaginaAtual?.DisplayAlert(titulo, mensagem, botao) ?? Task.CompletedTask;

	/// <summary>Chamado em OnAppearing - LoginPageViewModel.Load() do PegadaMV.</summary>
	[RelayCommand]
	private async Task CarregarAsync()
	{
		Login = Preferences.Default.Get(ChavePreferenciaLogin, string.Empty);
		Senha = Preferences.Default.Get(ChavePreferenciaSenha, string.Empty);

		try
		{
			NumeroVersao = await _parametros.ObterValorAsync(ChaveVersaoSistema) ?? string.Empty;
		}
		catch (Exception ex)
		{
			await AvisarAsync(ex.Message);
		}
	}

	/// <summary>Toque na bandeira: troca o idioma na hora; so e gravado ao entrar.</summary>
	[RelayCommand]
	private void SelecionarIdioma(string idioma)
	{
		Textos.Idioma = idioma;
		OnPropertyChanged(nameof(IdiomaEnSelecionado));
		OnPropertyChanged(nameof(IdiomaPtSelecionado));
		OnPropertyChanged(nameof(IdiomaEsSelecionado));
	}

	// AllowConcurrentExecutions: sem isso o comando desabilita o botao enquanto roda e o iOS apaga o
	// texto dele (branco no branco). Quem impede o toque duplo e o IsBusy.
	[RelayCommand(AllowConcurrentExecutions = true)]
	private async Task EntrarAsync()
	{
		if (IsBusy)
			return;

		if (string.IsNullOrEmpty(Login) || string.IsNullOrEmpty(Senha) || Login.EndsWith(' '))
		{
			await AvisarAsync(Textos["LoginMsgInformeUsuarioSenha"]);
			return;
		}

		try
		{
			IsBusy = true;
			Textos.Salvar();
			MensagemCarregando = Textos["LoginPageVMMessageAutenticando"];

			var ultimoLogin = Preferences.Default.Get(ChavePreferenciaLogin, string.Empty);
			var resultado = await _usuarioService.AutenticarLocalAsync(Login, Senha, ultimoLogin);

			// Usuario que nao esta na base local: confere a versao antes de perguntar ao servidor.
			if (resultado is null && !await _usuarioService.SenhaEConferidaLocalmenteAsync(Login, ultimoLogin))
			{
				var versaoNova = await _atualizacaoService.BuscarVersaoNovaAsync();
				if (versaoNova is not null)
				{
					MensagemCarregando = string.Empty;
					await _atualizacaoService.AvisarEAbrirAsync(versaoNova);
					return;
				}

				resultado = await _usuarioService.AutenticarNoServidorAsync(Login, Senha);
			}

			MensagemCarregando = string.Empty;

			if (resultado is null)
			{
				await AvisarAsync(Textos["LoginMsgUsuarioSenhaInvalido"]);
				return;
			}

			Preferences.Default.Set(ChavePreferenciaLogin, resultado.Usuario.Login);
			Preferences.Default.Set(ChavePreferenciaSenha, Senha);

			_sessaoService.UsuarioLogado = resultado.Usuario;
			_sessaoService.AtendimentoAtual = null;

			if (resultado.Destino == DestinoLogin.SincronizarPorTempoLimite)
				await AvisarAsync(Textos["LoginMsgNecessarioSincronizar"], Textos["GlobalTituloAtencao"], Textos["LoginBtnSincronizar"]);

			if (resultado.Destino == DestinoLogin.Entrar)
				IrPara<MainTabsPage>();
			else
				IrPara<SincronizacaoPage>();
		}
		catch (Exception ex)
		{
			MensagemCarregando = string.Empty;
			await AvisarAsync(ex.InnerException?.Message ?? ex.Message);
		}
		finally
		{
			MensagemCarregando = string.Empty;
			IsBusy = false;
		}
	}

	// MainTabsPage/SincronizacaoPage nao ficam dentro do Shell (ver comentario no AppShell.xaml
	// sobre o bug da tab bar no Windows), entao a troca de tela e feita direto na Page da
	// janela, nao via Shell.Current.GoToAsync.
	private void IrPara<TPagina>() where TPagina : Page
	{
		if (Application.Current?.Windows.Count > 0)
			Application.Current.Windows[0].Page = _serviceProvider.GetRequiredService<TPagina>();
	}

	/// <summary>Engrenagem do Login - "Funcoes administrativas" do LoginPageViewModel (PegadaMV).</summary>
	[RelayCommand]
	private async Task SettingsAsync()
	{
		if (IsBusy || PaginaAtual is not { } pagina)
			return;

		string limparFotos = Textos["LoginMenuLimparFotos"], limparDados = Textos["LoginMenuLimparDados"];
		string gerarBackup = Textos["LoginMenuGerarBackup"], verLog = Textos["LoginMenuVisualizarLog"];

		var opcao = await pagina.DisplayActionSheet(
			Textos["LoginMenuTitulo"], Textos["CarrinhoBtnCancelar"], null, limparFotos, limparDados, gerarBackup, verLog);

		// No iPad o menu e um popover que ainda esta fechando quando o Task termina: um alerta
		// aberto nesse meio-tempo e descartado pelo UIKit sem erro.
		await Task.Delay(400);

		if (opcao == limparFotos && await ConfirmarAsync("LoginMsgConfirmaLimparFotos"))
			await LimparAsync(_manutencaoLocalService.LimparFotosAsync, "LoginPageVMMessageFotosSendoApagadas", "LoginPageVMMessageFotosApagadas", "LoginPageVMMessageErroLimparFotos");
		else if (opcao == limparDados && await ConfirmarAsync("LoginMsgConfirmaLimparDados"))
			await LimparAsync(_manutencaoLocalService.LimparDadosAsync, "LoginPageVMMessageDadosSendoApagados", "LoginPageVMMessageDadosApagados", "LoginPageVMMessageErroLimparDados");
		else if (opcao == gerarBackup && await ConfirmarAsync("LoginMsgConfirmaBackup"))
			await GerarBackupAsync();
		else if (opcao == verLog)
		{
			AtualizarLog();
			LogVisivel = true;
		}
	}

	private static Task<bool> ConfirmarAsync(string chave) =>
		PaginaAtual?.DisplayAlert(Textos["GlobalTituloAtencao"], Textos[chave], Textos["PegCadClienteBtnSim"], Textos["PegCadClienteBtnNao"])
		?? Task.FromResult(false);

	private async Task LimparAsync(Func<Task> limpar, string chaveEspera, string chaveSucesso, string chaveErro)
	{
		string mensagem;
		try
		{
			IsBusy = true;
			MensagemCarregando = Textos[chaveEspera];
			await limpar();
			mensagem = Textos[chaveSucesso];
		}
		catch (Exception ex)
		{
			mensagem = $"{Textos[chaveErro]} {ex.Message}";
		}
		finally
		{
			MensagemCarregando = string.Empty;
			IsBusy = false;
		}

		await AvisarAsync(mensagem);
	}

	private async Task GerarBackupAsync()
	{
		string mensagem, titulo = NomeApp;
		try
		{
			IsBusy = true;

			if (!await _backupService.EnvioConfiguradoAsync())
			{
				mensagem = Textos["LoginMsgBackupNaoConfigurado"];
			}
			else if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
			{
				titulo = Textos["LoginMsgSemAcessoInternet"];
				mensagem = Textos["LoginMsgVerificarConexao"];
			}
			else
			{
				MensagemCarregando = Textos["LoginMsgGerandoBackup"];
				var zip = await _backupService.GerarAsync();

				var enviando = Textos["LoginMsgEnviandoBackup"];
				MensagemCarregando = enviando;
				var enviou = await _backupService.EnviarAsync(zip, new Progress<int>(p =>
				{
					// O ultimo aviso de progresso pode chegar depois do fim do envio.
					if (IsBusy)
						MensagemCarregando = $"{enviando} {p}%";
				}));

				mensagem = Textos[enviou ? "LoginMsgBackupSucesso" : "LoginMsgBackupErro"];
			}
		}
		catch (HttpRequestException)
		{
			mensagem = Textos["LoginMsgBackupErro"];
		}
		catch (Exception ex)
		{
			mensagem = ex.Message;
		}
		finally
		{
			// O zip so existe para o envio.
			BackupService.ApagarTemporarios();
			IsBusy = false;
			MensagemCarregando = string.Empty;
		}

		await AvisarAsync(mensagem, titulo);
	}

	[RelayCommand]
	private void AtualizarLog()
	{
		var log = LogTransmissao.Ler();
		ConteudoLog = string.IsNullOrWhiteSpace(log) ? "Nenhum log registrado ainda." : log;
	}

	[RelayCommand]
	private async Task LimparLogAsync()
	{
		if (PaginaAtual is { } pagina && await pagina.DisplayAlert("Limpar Log", "Deseja realmente limpar o log?", "Sim", "Não"))
		{
			LogTransmissao.Limpar();
			AtualizarLog();
		}
	}

	[RelayCommand]
	private void FecharLog() => LogVisivel = false;
}
