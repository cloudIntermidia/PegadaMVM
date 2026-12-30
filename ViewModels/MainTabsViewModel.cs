using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Services.Sync;
using PegadaMVM.Views;
using PegadaMVM.Views.Shared;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Dono do estado da MainTabsPage: qual aba esta selecionada, qual conteudo aparece no
/// meio (entre o cabecalho e a tab bar, que ficam fixos), e as acoes do cabecalho
/// (Atendimento/Comunicacao/Novidades/Sync/Sair). HeaderView e BottomTabBarView nao tem
/// ViewModel proprio - herdam este via BindingContext, porque so existem dentro desta pagina.
/// </summary>
public partial class MainTabsViewModel : BaseViewModel
{
	private const string NomeApp = "Pegada";
	private const string ChaveVersaoSistema = "VERSAOSISTEMA_XAM";

	private readonly SessaoService _sessaoService;
	private readonly ParametroSincronizacaoStore _parametros;
	private readonly IServiceProvider _serviceProvider;
	private readonly ConteudoNavegacaoService _navegacaoConteudoService;
	private readonly AtendimentoService _atendimentoService;
	private readonly CarrinhoService _carrinhoService;
	private readonly CabecalhoService _cabecalhoService;

	private readonly CatalogoView _catalogoView;
	private readonly CarrinhoView _carrinhoView;
	private readonly ComunicacaoView _comunicacaoView;
	private readonly NegocioView _negocioView;
	private readonly ProntaEntregaView _prontaEntregaView;
	private readonly MaisView _maisView = new();

	/// <summary>
	/// Pilha da navegacao "avulsa" (Catalogo -> Combinacoes -> Detalhe do Produto, ver
	/// ConteudoNavegacaoService) - cada NavegarPara empilha o conteudo atual, cada Voltar
	/// desempilha um nivel. Precisa ser pilha de verdade (nao so "1 anterior") porque ha mais
	/// de 2 niveis: um slot unico seria sobrescrito no 2o NavegarPara e faria o Voltar de
	/// Combinacoes (depois de já ter vindo do Detalhe) ficar preso na mesma tela.
	/// </summary>
	private readonly Stack<View> _historicoConteudo = new();

	/// <summary>Tela em que o Catalogo estava ao trocar de aba (lista, Combinacoes ou Detalhe).</summary>
	private View _conteudoCatalogo;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(MostraCabecalho))]
	private string tabSelecionada = Abas.Catalogo;

	[ObservableProperty]
	private View conteudoAtual;

	/// <summary>Os sites ocupam a tela toda, menos a barra inferior.</summary>
	public bool MostraCabecalho => !Abas.Sites.ContainsKey(TabSelecionada);

	[ObservableProperty]
	private string versaoSistema = string.Empty;

	/// <summary>Logo da marca do usuario, ou a do app enquanto ela nao for sincronizada.</summary>
	[ObservableProperty]
	private ImageSource logo = "logo_branca.png";

	/// <summary>Numero no icone do Carrinho: carrinhos em digitacao e criticados do atendimento em uso.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TemCarrinhos))]
	private int qtdCarrinhos;

	public bool TemCarrinhos => QtdCarrinhos > 0;

	/// <summary>Popup "Selecao Atendimento" - fica por cima do cabecalho, por isso nao usa ConteudoAtual.</summary>
	[ObservableProperty]
	private bool isSelecaoAtendimentoAberta;

	[ObservableProperty]
	private IReadOnlyList<Atendimento> atendimentos = [];

	[ObservableProperty]
	private bool isNovidadesAberta;

	[ObservableProperty]
	private IReadOnlyList<Novidade> novidades = [];

	/// <summary>Instancia da NovoAtendimentoView resolvida via DI quando "Novo Atendimento" e tocado - null enquanto o painel esta fechado.</summary>
	[ObservableProperty]
	private View? novoAtendimentoOverlay;

	[ObservableProperty]
	private bool isNovoAtendimentoAberto;

	public string LoginUsuario => _sessaoService.UsuarioLogado?.Login ?? string.Empty;

	public bool TemAtendimento => _sessaoService.AtendimentoAtual is not null;

	/// <summary>
	/// Nome embaixo do botao Atendimento: sem o codigo do cliente ("12345 - NOME") e sem espacos repetidos.
	/// </summary>
	public string NomeAtendimento
	{
		get
		{
			if (_sessaoService.AtendimentoAtual is not { } atendimento)
				return string.Empty;

			var nome = atendimento.EhGrupo ? atendimento.Descricao : CodigoDoCliente().Replace(atendimento.Descricao, "$1");
			return EspacosRepetidos().Replace(nome, " ").Trim();
		}
	}

	/// <summary>O texto do botao faz parte da imagem: ha uma por idioma.</summary>
	public string ImagemAtendimento => Traducao.Instancia.Idioma switch
	{
		"en" => "btn_atendimento_en.png",
		"es" => "btn_atendimento_es.png",
		_ => "btn_atendimento.png",
	};

	[GeneratedRegex(@"^\s*\S+\s+-\s+(.+)$")]
	private static partial Regex CodigoDoCliente();

	[GeneratedRegex(@"\s+")]
	private static partial Regex EspacosRepetidos();

	public MainTabsViewModel(SessaoService sessaoService, ParametroSincronizacaoStore parametros, IServiceProvider serviceProvider, ConteudoNavegacaoService navegacaoConteudoService, AtendimentoService atendimentoService, CarrinhoService carrinhoService, CabecalhoService cabecalhoService, CatalogoView catalogoView, ComunicacaoView comunicacaoView, ProntaEntregaView prontaEntregaView, CarrinhoView carrinhoView, NegocioView negocioView)
	{
		_negocioView = negocioView;
		_carrinhoView = carrinhoView;
		_prontaEntregaView = prontaEntregaView;
		_comunicacaoView = comunicacaoView;
		_sessaoService = sessaoService;
		_parametros = parametros;
		_serviceProvider = serviceProvider;
		_navegacaoConteudoService = navegacaoConteudoService;
		_atendimentoService = atendimentoService;
		_carrinhoService = carrinhoService;
		_cabecalhoService = cabecalhoService;
		_catalogoView = catalogoView;
		conteudoAtual = _catalogoView;

		_conteudoCatalogo = _catalogoView;
		_navegacaoConteudoService.NavegarSolicitado += AoNavegar;
		_navegacaoConteudoService.VoltarSolicitado += AoVoltar;
		_navegacaoConteudoService.ProntaEntregaSolicitada += AoAbrirProntaEntrega;
		_navegacaoConteudoService.AbaSolicitada += AoAbrirAba;
		_sessaoService.AtendimentoAlterado += AoAlterarAtendimento;
		_sessaoService.CarrinhosAlterados += AoAlterarCarrinhos;
	}

	private void AoNavegar(View view)
	{
		_historicoConteudo.Push(ConteudoAtual);
		ConteudoAtual = view;
	}

	private void AoVoltar()
	{
		if (_historicoConteudo.Count > 0)
			ConteudoAtual = _historicoConteudo.Pop();
	}

	private void AoAbrirAba(string aba)
	{
		if (PodeAbrir(aba))
			SelecionarTab(aba);
	}

	private void AoAbrirProntaEntrega(PedidoProntaEntrega pedido)
	{
		SelecionarTab(Abas.ProntaEntrega);
		_ = _prontaEntregaView.ConsultarProdutoAsync(pedido);
	}

	private void AoAlterarAtendimento()
	{
		// Logoff: os servicos sao unicos no app e esta pagina e descartada - solta os eventos para ela
		// nao continuar respondendo junto com a do proximo login.
		if (_sessaoService.UsuarioLogado is null)
		{
			_navegacaoConteudoService.NavegarSolicitado -= AoNavegar;
			_navegacaoConteudoService.VoltarSolicitado -= AoVoltar;
			_navegacaoConteudoService.ProntaEntregaSolicitada -= AoAbrirProntaEntrega;
			_navegacaoConteudoService.AbaSolicitada -= AoAbrirAba;
			_sessaoService.AtendimentoAlterado -= AoAlterarAtendimento;
			_sessaoService.CarrinhosAlterados -= AoAlterarCarrinhos;
			return;
		}

		OnPropertyChanged(nameof(NomeAtendimento));
		OnPropertyChanged(nameof(TemAtendimento));
		AoAlterarCarrinhos();

		// Combinacoes/Detalhe guardados com o Catalogo escondido sao do atendimento anterior.
		if (TabSelecionada != Abas.Catalogo)
		{
			_historicoConteudo.Clear();
			_conteudoCatalogo = _catalogoView;
		}
		else if (ConteudoAtual.BindingContext is IAcompanhaAtendimento tela)
		{
			_ = ProtegerAsync(tela.AoAlterarAtendimentoAsync);
		}
	}

	private async void AoAlterarCarrinhos() => await ProtegerAsync(AtualizarQtdCarrinhosAsync);

	private async Task AtualizarQtdCarrinhosAsync()
	{
		var codAtendimento = _sessaoService.AtendimentoAtual?.CodAtendimento;
		var quantidade = codAtendimento is not null && _sessaoService.UsuarioLogado is { } usuario
			? await _carrinhoService.ContarCarrinhosAsync(codAtendimento, usuario)
			: 0;

		// Outro atendimento entrou em uso durante a contagem: vale a dele.
		if (codAtendimento == _sessaoService.AtendimentoAtual?.CodAtendimento)
			QtdCarrinhos = quantidade;
	}

	/// <summary>
	/// Chamado em OnAppearing: ao entrar e ao voltar da Sincronizacao, que pode trazer a logo e mexer nos
	/// carrinhos. O atendimento em uso na ultima vez volta sozinho.
	/// </summary>
	[RelayCommand]
	private Task CarregarAsync() => ProtegerAsync(async () =>
	{
		if (_sessaoService.UsuarioLogado is not { } usuario)
			return;

		VersaoSistema = await _parametros.ObterValorAsync(ChaveVersaoSistema) ?? string.Empty;

		if (await _cabecalhoService.BuscarLogoAsync(usuario.CodMarca) is { } logoMarca)
			Logo = logoMarca;

		if (_sessaoService.AtendimentoAtual is null && await _atendimentoService.BuscarAtendimentoEmUsoAsync(usuario) is { } emUso)
			_sessaoService.AtendimentoAtual = emUso;
		else
			await AtualizarQtdCarrinhosAsync();
	});

	/// <summary>Erro de banco vira aviso em vez de fechar o app.</summary>
	private static async Task ProtegerAsync(Func<Task> acao)
	{
		try
		{
			await acao();
		}
		catch (Exception ex)
		{
			await AvisarAsync(ex.Message);
		}
	}

	private static Task AvisarAsync(string mensagem, string titulo = NomeApp) =>
		PaginaAtual?.DisplayAlert(titulo, mensagem, "OK") ?? Task.CompletedTask;

	// MainTabsPage nao fica dentro de um Shell (ver comentario no AppShell.xaml), entao
	// os alertas usam a Page atual da janela em vez de Shell.Current.
	private static Page? PaginaAtual =>
		Application.Current?.Windows.Count > 0 ? Application.Current.Windows[0].Page : null;

	/// <summary>O tipo de pessoa 6 so consulta: nao tem carrinho, negocio nem pedido facil.</summary>
	public bool PodeAbrir(string aba) =>
		_sessaoService.UsuarioLogado?.CodTipoPessoa != "6" || aba is not (Abas.Carrinho or Abas.Negocio or Abas.PedidoFacil);

	[RelayCommand]
	private void SelecionarTab(string tab)
	{
		var estavaNoCatalogo = TabSelecionada == Abas.Catalogo;

		// Tocar em Catalogo estando nas Combinacoes ou no Detalhe volta para a lista.
		if (tab == Abas.Catalogo && estavaNoCatalogo)
		{
			_historicoConteudo.Clear();
			ConteudoAtual = _catalogoView;
			return;
		}

		if (tab == TabSelecionada)
			return;

		// O Catalogo fica parado onde estava enquanto outra aba e usada.
		if (estavaNoCatalogo)
			_conteudoCatalogo = ConteudoAtual;

		var anterior = ConteudoAtual;
		TabSelecionada = tab;
		ConteudoAtual = tab switch
		{
			Abas.ProntaEntrega => _prontaEntregaView,
			Abas.Carrinho => _carrinhoView,
			Abas.Comunicacao => _comunicacaoView,
			Abas.Negocio => _negocioView,
			Abas.Mais => _maisView,
			_ when Abas.Sites.TryGetValue(tab, out var endereco) => new WebView { Source = endereco },
			_ => _conteudoCatalogo,
		};

		// O site e aberto de novo a cada vez; o que ficou para tras para de rodar.
		if (anterior is WebView site)
			site.Source = "about:blank";
	}

	/// <summary>Botao Atendimento do cabecalho.</summary>
	[RelayCommand]
	private Task AtendimentoAsync() => ProtegerAsync(async () =>
	{
		await CarregarAtendimentosAsync();
		IsSelecaoAtendimentoAberta = true;
	});

	private async Task CarregarAtendimentosAsync()
	{
		if (_sessaoService.UsuarioLogado is { } usuario)
			Atendimentos = await _atendimentoService.BuscarAtendimentosAsync(usuario);
	}

	[RelayCommand]
	private void FecharSelecaoAtendimento() => IsSelecaoAtendimentoAberta = false;

	/// <summary>Toque num atendimento da lista. Tocar no que ja esta em uso so fecha o popup.</summary>
	[RelayCommand]
	private Task SelecionarAtendimentoAsync(Atendimento atendimento) => ProtegerAsync(async () =>
	{
		if (!IsSelecaoAtendimentoAberta)
			return;

		IsSelecaoAtendimentoAberta = false;
		if (atendimento.CodAtendimento == _sessaoService.AtendimentoAtual?.CodAtendimento)
			return;

		await _atendimentoService.AtivarAsync(atendimento.CodAtendimento);
		_sessaoService.AtendimentoAtual = atendimento;
	});

	/// <summary>Lixeira: encerra o atendimento, se nao houver carrinho aberto nele.</summary>
	[RelayCommand]
	private Task FecharAtendimentoAsync(Atendimento atendimento) => ProtegerAsync(async () =>
	{
		if (!await _atendimentoService.FecharAtendimentoAsync(atendimento.CodAtendimento))
		{
			await AvisarAsync(
				Traducao.Instancia["CabecalhoVMMessageAtendimentoNaoPodeSerFechado"] + "\n" +
				Traducao.Instancia["CabecalhoVMMessageAtendimentoNecessarioFinalizarCarrinhos"]);
			return;
		}

		if (_sessaoService.AtendimentoAtual?.CodAtendimento == atendimento.CodAtendimento)
			_sessaoService.AtendimentoAtual = null;

		await CarregarAtendimentosAsync();
	});

	/// <summary>Estrela: apaga os produtos favoritados no atendimento.</summary>
	[RelayCommand]
	private Task LimparFavoritosAsync(Atendimento atendimento) => ProtegerAsync(async () =>
	{
		// Textos iguais aos do PegadaMV, que nao os traduz.
		if (PaginaAtual is not { } pagina ||
		    !await pagina.DisplayAlert("Favoritos", "Esta ação removerá todos os produtos selecionados como favoritos, deseja proceguir?", "Sim", "Não"))
			return;

		await _atendimentoService.LimparFavoritosAsync(atendimento.CodAtendimento);
		await AvisarAsync("Lista apagada com sucesso!", "Favoritos");
	});

	/// <summary>"Novo Atendimento": troca a lista pela escolha de cliente ou grupo.</summary>
	[RelayCommand]
	private void NovoAtendimento()
	{
		IsSelecaoAtendimentoAberta = false;

		var view = _serviceProvider.GetRequiredService<NovoAtendimentoView>();
		var viewModel = (NovoAtendimentoViewModel)view.BindingContext;

		viewModel.AtendimentoAberto += atendimento =>
		{
			FecharNovoAtendimento();
			_sessaoService.AtendimentoAtual = atendimento;
		};
		viewModel.Cancelado += FecharNovoAtendimento;

		NovoAtendimentoOverlay = view;
		IsNovoAtendimentoAberto = true;
		viewModel.CarregarCommand.Execute(null);
	}

	private void FecharNovoAtendimento()
	{
		IsNovoAtendimentoAberto = false;
		NovoAtendimentoOverlay = null;
	}

	/// <summary>Atalho para a aba de marketing.</summary>
	[RelayCommand]
	private void Comunicacao() => SelecionarTab(Abas.Comunicacao);

	[RelayCommand]
	private Task NovidadeAsync() => ProtegerAsync(async () =>
	{
		Novidades = await _cabecalhoService.BuscarNovidadesAsync();
		IsNovidadesAberta = true;
	});

	[RelayCommand]
	private void FecharNovidades() => IsNovidadesAberta = false;

	[RelayCommand]
	private async Task SincronizarAsync()
	{
		if (PaginaAtual is not null)
		{
			var sincronizacaoPage = _serviceProvider.GetRequiredService<SincronizacaoPage>();
			await PaginaAtual.Navigation.PushModalAsync(sincronizacaoPage);
			// Os pedidos mostrados podem mudar com a carga.
			_negocioView.Recomecar();
		}
	}

	[RelayCommand]
	private async Task LogoffAsync()
	{
		if (PaginaAtual is not { } pagina ||
		    !await pagina.DisplayAlert(NomeApp, Traducao.Instancia["CabecalhoVMMessageDesejaRealmenteSairdoSistema"], "SIM", "NÃO"))
			return;

		_sessaoService.UsuarioLogado = null;
		_sessaoService.AtendimentoAtual = null;

		var appShell = _serviceProvider.GetRequiredService<AppShell>();

		if (Application.Current?.Windows.Count > 0)
			Application.Current.Windows[0].Page = appShell;
	}
}
