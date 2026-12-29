using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using PegadaMVM.Idiomas;
using PegadaMVM.Services;
using PegadaMVM.Services.Sync;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Linha do menu "O que deseja sincronizar?".</summary>
public record ItemMenuSincronizacao(string Texto, IAsyncRelayCommand Comando);

/// <summary>
/// Porte de SincronizacaoPageViewModel (PegadaMV) com o menu do SynchronizerViewController
/// (PegadaIOS): a tela ja abre perguntando o que sincronizar. O trabalho e do SyncService; aqui fica
/// so o que o usuario ve. Textos que o PegadaMV tem fixos em portugues continuam fixos.
/// </summary>
public partial class SincronizacaoViewModel : BaseViewModel
{
	private const string NomeApp = "Pegada";
	private const long IntervaloProgressoMs = 200;

	private readonly SyncService _syncService;
	private readonly SessaoService _sessaoService;
	private readonly AtualizacaoService _atualizacaoService;
	private readonly IServiceProvider _serviceProvider;

	private readonly Stopwatch _relogioProgresso = Stopwatch.StartNew();
	private CancellationTokenSource? _cancelamento;
	private bool _menuJaAberto;

	[ObservableProperty]
	private bool menuVisivel;

	[ObservableProperty]
	private IReadOnlyList<ItemMenuSincronizacao> itensMenu = Array.Empty<ItemMenuSincronizacao>();

	[ObservableProperty]
	private string tabelaAtual = string.Empty;

	[ObservableProperty]
	private double remessaProgressValue;

	[ObservableProperty]
	private string remessa = "0 / 0";

	[ObservableProperty]
	private string percentualTabela = "0 % ";

	[ObservableProperty]
	private double progressTotalValue;

	[ObservableProperty]
	private string totalTabelas = "0 / 0";

	[ObservableProperty]
	private string percentualTotal = "0 % ";

	public SincronizacaoViewModel(SyncService syncService, SessaoService sessaoService, AtualizacaoService atualizacaoService, IServiceProvider serviceProvider)
	{
		_syncService = syncService;
		_sessaoService = sessaoService;
		_atualizacaoService = atualizacaoService;
		_serviceProvider = serviceProvider;
	}

	private static Traducao Textos => Traducao.Instancia;

	private static Page? PaginaAtual =>
		Application.Current?.Windows.Count > 0 ? Application.Current.Windows[0].Page : null;

	private static Task AvisarAsync(string mensagem, string titulo = NomeApp, string botao = "OK") =>
		PaginaAtual?.DisplayAlert(titulo, mensagem, botao) ?? Task.CompletedTask;

	private static Task<bool> ConfirmarAsync(string chave) =>
		PaginaAtual?.DisplayAlert(NomeApp, Textos[chave], Textos["SincronizacaoMessageSim"], Textos["SincronizacaoMessageNao"])
		?? Task.FromResult(false);

	/// <summary>Chamado ao aparecer a pagina (tambem ao voltar de outro app): o menu so abre sozinho na primeira vez.</summary>
	public async Task ExibirMenuAoAbrirAsync()
	{
		if (_menuJaAberto)
			return;

		_menuJaAberto = true;

		var itens = new List<ItemMenuSincronizacao>
		{
			Item("SincronizacaoMenuDados", OpcaoSincronizacao.Dados),
			Item("SincronizacaoMenuFotos", OpcaoSincronizacao.Fotos),
			Item("SincronizacaoMenuMarketing", OpcaoSincronizacao.Marketing),
		};

		if (await _syncService.PermiteExpressaAsync())
			itens.Add(Item("SincronizacaoMenuDadosExpressa", OpcaoSincronizacao.DadosExpressa));

		itens.Add(Item("SincronizacaoMenuCompleta", OpcaoSincronizacao.Completa));
		itens.Add(new(Textos["SincronizacaoMenuDesbloquear"], new AsyncRelayCommand(VoltarAsync)));
		itens.Add(new(Textos["SincronizacaoMenuCancelar"], new AsyncRelayCommand(VoltarAsync)));

		ItensMenu = itens;
		MenuVisivel = true;
	}

	private ItemMenuSincronizacao Item(string chave, OpcaoSincronizacao opcao) =>
		new(Textos[chave], new AsyncRelayCommand(() => SincronizarAsync(opcao)));

	private async Task SincronizarAsync(OpcaoSincronizacao opcao)
	{
		MenuVisivel = false;

		if (IsBusy || _sessaoService.UsuarioLogado is not { } usuario)
			return;

		var cancelamento = _cancelamento = new CancellationTokenSource();
		try
		{
			IsBusy = true;
			AtualizarProgresso(new SyncProgress(string.Empty, 0, 0));
			// Com o bloqueio automatico o iOS suspende o app no meio da sincronizacao e pode encerra-lo.
			DeviceDisplay.Current.KeepScreenOn = true;

			if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
			{
				await AvisarAsync(Textos["SincronizacaoMessageSemConexao"]);
				return;
			}

			// ChecarVersao (PegadaMV): a expressa nao valida versao.
			if (opcao != OpcaoSincronizacao.DadosExpressa && await _atualizacaoService.BuscarVersaoNovaAsync() is { } versaoNova)
			{
				await _atualizacaoService.AvisarEAbrirAsync(versaoNova);
				return;
			}

			var relogio = Stopwatch.StartNew();
			var progresso = new Progress<SyncProgress>(AtualizarProgresso);
			var resultado = await Task.Run(() => _syncService.ExecutarAsync(opcao, usuario, progresso, cancelamento.Token));
			relogio.Stop();

			DeviceDisplay.Current.KeepScreenOn = false;
			await AvisarConclusaoAsync(resultado, relogio.Elapsed);
			VoltarParaLogin();
		}
		catch (OperationCanceledException) when (cancelamento.IsCancellationRequested)
		{
			// O usuario cancelou e a tela ja foi fechada.
		}
		catch (Exception ex)
		{
			DeviceDisplay.Current.KeepScreenOn = false;

			if (cancelamento.IsCancellationRequested)
				return;

			if (ex is SyncException { FalhaDeRede: true })
				await AvisarAsync("A Sincronização não foi concluída.", "Erro na Sincronização, servidor indisponível, tente mais tarde.", "Ok");
			else
				await AvisarAsync($"{Textos["SincronizacaoMessageErroSincronizacao"]} {ex.InnerException?.Message ?? ex.Message}.");

			if (await ConfirmarAsync("SincronizacaoMessageSairTela"))
				VoltarParaLogin();
			else
				MenuVisivel = true;
		}
		finally
		{
			DeviceDisplay.Current.KeepScreenOn = false;
			IsBusy = false;
		}
	}

	private static async Task AvisarConclusaoAsync(SyncResult resultado, TimeSpan duracao)
	{
		if (resultado.ErrosFotos.Count > 0)
		{
			await AvisarAsync($"{Textos["SincronizacaoMessageErroSincronizacaoFotos"]}\n\n" +
				$"{Textos["SincronizacaoMessageErroSincronizacaoFotosAlgumas"]}\n{Juntar(resultado.ErrosFotos)}");
		}

		if (resultado.ErrosMarketing.Count > 0)
			await AvisarAsync($"{Textos["SincronizacaoMessageErroBaixarArquivo"]}\n{Juntar(resultado.ErrosMarketing)}");

		var mensagem = $@"{Textos["SincronizacaoMessageFInalizada"]} {duracao:hh\:mm\:ss\.ff}.";
		if (resultado.TabelasPendentes.Count > 0)
			mensagem += $"\n\n{resultado.TabelasPendentes.Count} tabela(s) ficaram pendentes e serão baixadas de novo na próxima sincronização:\n{Juntar(resultado.TabelasPendentes)}";

		await AvisarAsync(mensagem, "Sincronização");
	}

	/// <summary>Limita a lista: um alerta com centenas de linhas empurra o botao OK para fora da tela.</summary>
	private static string Juntar(List<string> linhas)
	{
		const int maximo = 8;
		var texto = string.Join("\n", linhas.Take(maximo));
		return linhas.Count > maximo ? $"{texto}\n(+{linhas.Count - maximo})" : texto;
	}

	private void AtualizarProgresso(SyncProgress progresso)
	{
		// As tabelas baixam em paralelo: sem o intervalo os textos trocariam rapido demais para ler.
		var inicioOuFim = progresso.BlocoAtual == 0 || progresso.BlocoAtual >= progresso.BlocosTotal;
		if (!inicioOuFim && _relogioProgresso.ElapsedMilliseconds < IntervaloProgressoMs)
			return;

		_relogioProgresso.Restart();
		TabelaAtual = progresso.Marketing
			? $"{Textos["SincronizacaoMessageBaixanfoMarketing"]} {progresso.Tabela}"
			: progresso.Tabela;

		Remessa = $"{progresso.BlocoAtual} / {progresso.BlocosTotal}";
		var tabela = Percentual(progresso.BlocoAtual, progresso.BlocosTotal);
		PercentualTabela = $"{tabela} % ";
		RemessaProgressValue = tabela / 100d;

		TotalTabelas = $"{progresso.TabelasConcluidas} / {progresso.TabelasTotal}";
		var total = Percentual(progresso.TabelasConcluidas, progresso.TabelasTotal);
		PercentualTotal = $"{total} % ";
		ProgressTotalValue = total / 100d;
	}

	private static int Percentual(int atual, int total) => total == 0 ? 0 : Math.Min(100 * atual / total, 100);

	[RelayCommand]
	private Task CancelarAsync() => SairAsync("SincronizacaoMessageDesejaRealmenteCancelarSinc");

	[RelayCommand]
	private Task OkAsync() => SairAsync("SincronizacaoMessageDesejaRealmenteSair");

	private async Task SairAsync(string chavePergunta)
	{
		if (await ConfirmarAsync(chavePergunta))
			await VoltarAsync();
	}

	/// <summary>
	/// GoBackAsync do PegadaMV: volta para a tela que abriu a sincronizacao. Aberta pelo app ja
	/// logado (modal), volta para ele; aberta pelo Login, onde sincronizar era obrigatorio, volta ao Login.
	/// </summary>
	private async Task VoltarAsync()
	{
		MenuVisivel = false;
		_cancelamento?.Cancel();

		if (PaginaAtual is { } pagina && pagina.Navigation.ModalStack.Count > 0)
			await pagina.Navigation.PopModalAsync();
		else
			VoltarParaLogin();
	}

	/// <summary>Fim da sincronizacao: entra de novo, ja com os dados que chegaram.</summary>
	private void VoltarParaLogin()
	{
		_sessaoService.UsuarioLogado = null;
		_sessaoService.AtendimentoAtual = null;

		if (Application.Current?.Windows.Count > 0)
			Application.Current.Windows[0].Page = _serviceProvider.GetRequiredService<LoginPage>();
	}
}
