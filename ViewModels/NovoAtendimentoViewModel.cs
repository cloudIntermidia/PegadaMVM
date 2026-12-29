using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Novo Atendimento (NovoAtendimentoViewModel do Pegada.Core): escolha do cliente, ou do grupo (rede), e
/// da tabela de preco. Ao tocar no cliente a tabela dele ja vem sugerida - ver TabelaPrecoService. O
/// preposto so e exibido; o PegadaMV tambem nao o grava no atendimento.
/// </summary>
public partial class NovoAtendimentoViewModel : BaseViewModel
{
	private const string NomeApp = "Pegada";

	private readonly ClienteService _clienteService;
	private readonly AtendimentoService _atendimentoService;
	private readonly TabelaPrecoService _tabelaPrecoService;
	private readonly SessaoService _sessaoService;
	private readonly TransmissaoClienteService _transmissaoClienteService;
	private readonly IServiceProvider _serviceProvider;

	private List<Cliente> _todosClientes = [];
	private List<GrupoCliente> _todosGrupos = [];
	private List<OpcaoFiltro>? _cidades;

	private Cliente? _clienteSelecionado;
	private GrupoCliente? _grupoSelecionado;
	private List<Cliente> _clientesDoGrupo = [];
	private TabelaPreco? _tabelaPreco;
	private Action<OpcaoFiltro>? _aoEscolherOpcao;
	private int _sequenciaPesquisa;

	/// <summary>Atendimento gravado e em uso: quem abriu a tela a fecha e atualiza a sessao.</summary>
	public event Action<Atendimento>? AtendimentoAberto;

	public event Action? Cancelado;

	[ObservableProperty] private IReadOnlyList<Cliente> clientes = [];
	[ObservableProperty] private IReadOnlyList<GrupoCliente> grupos = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(PlaceholderPesquisa))]
	private bool isModoGrupo;

	[ObservableProperty] private string filtroPesquisa = string.Empty;

	[ObservableProperty] private IReadOnlyList<OpcaoFiltro> prepostos = [];
	[ObservableProperty] private OpcaoFiltro? prepostoSelecionado;
	[ObservableProperty] private OpcaoFiltro? ufSelecionada;
	[ObservableProperty] private OpcaoFiltro? cidadeSelecionada;
	[ObservableProperty] private OpcaoFiltro? situacaoSelecionada;
	[ObservableProperty] private OpcaoFiltro? classeRiscoSelecionada;
	[ObservableProperty] private OpcaoFiltro? statusSelecionado;

	/// <summary>Modo "Atualizar Cadastro": mostra os checks e troca os dois primeiros botoes do rodape.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TextoAtualizarCadastro))]
	[NotifyPropertyChangedFor(nameof(TextoTransmitir))]
	private bool isModoAtualizacao;

	[ObservableProperty] private string descricaoTabelaPreco = Texto("CatalogoTabelaPreco");
	[ObservableProperty] private IReadOnlyList<TabelaPreco> tabelasPreco = [];
	[ObservableProperty] private bool popupTabelaAberto;

	[ObservableProperty] private IReadOnlyList<OpcaoFiltro> opcoes = [];
	[ObservableProperty] private bool popupOpcoesAberto;

	/// <summary>O popup de classe de risco e bem mais largo: as descricoes sao frases.</summary>
	[ObservableProperty] private bool popupOpcoesLargo;

	[ObservableProperty] private InfoCliente? info;
	[ObservableProperty] private string mensagemEspera = string.Empty;

	public string PlaceholderPesquisa => Texto(IsModoGrupo ? "EdicaoAtendimentoPlaceholderGrupo" : "SelecaoClientePlaceholderPesquisa");
	public string TextoAtualizarCadastro => Texto(IsModoAtualizacao ? "CarrinhoBtnCancelar" : "EdicaoAtendimentoBtnAtualizarCadastro");
	public string TextoTransmitir => Texto(IsModoAtualizacao ? "EdicaoAtendimentoBtnAtualizarSelecionados" : "EdicaoAtendimentoBtnTransmitirCliente");

	public NovoAtendimentoViewModel(ClienteService clienteService, AtendimentoService atendimentoService, TabelaPrecoService tabelaPrecoService, SessaoService sessaoService, TransmissaoClienteService transmissaoClienteService, IServiceProvider serviceProvider)
	{
		_transmissaoClienteService = transmissaoClienteService;
		_serviceProvider = serviceProvider;
		_clienteService = clienteService;
		_atendimentoService = atendimentoService;
		_tabelaPrecoService = tabelaPrecoService;
		_sessaoService = sessaoService;
	}

	private Usuario Usuario => _sessaoService.UsuarioLogado ?? throw new InvalidOperationException("Nenhum usuario logado.");

	private static string Texto(string chave) => Traducao.Instancia[chave];

	private static Task AvisarAsync(string mensagem, string titulo = NomeApp)
	{
		var pagina = Application.Current?.Windows.FirstOrDefault()?.Page;
		return pagina?.DisplayAlert(titulo, mensagem, "OK") ?? Task.CompletedTask;
	}

	/// <summary>Erro de banco ou de rede vira aviso em vez de fechar o app.</summary>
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

	private async Task ComEsperaAsync(string mensagem, Func<Task> acao)
	{
		MensagemEspera = mensagem;
		IsBusy = true;
		try
		{
			await acao();
		}
		finally
		{
			IsBusy = false;
		}
	}

	// ------------------------------------------------------------------ Listas

	[RelayCommand]
	private Task CarregarAsync() => ProtegerAsync(async () =>
	{
		Prepostos = await _clienteService.BuscarPrepostosAsync(Usuario.CodPessoa, Usuario.CodTipoPessoa);
		PrepostoSelecionado = Prepostos.FirstOrDefault();
		await PesquisarAsync();
	});

	private Task PesquisarAsync() => IsModoGrupo
		? ComEsperaAsync(Texto("NovoAtendMsgCarregandoGrupos"), async () =>
		{
			var sequencia = ++_sequenciaPesquisa;
			var resultado = await _clienteService.BuscarGruposAsync(Usuario);
			if (sequencia != _sequenciaPesquisa)
				return;

			_todosGrupos = resultado;
			FiltrarLista();
		})
		: ComEsperaAsync(Texto("NovoAtendMsgCarregandoClientes"), async () =>
		{
			var sequencia = ++_sequenciaPesquisa;
			// A cidade e gravada por nome no endereco, por isso vai a descricao.
			var cidade = CidadeSelecionada is null or { EhTodos: true } ? null : CidadeSelecionada.Descricao;
			var resultado = await _clienteService.BuscarClientesAsync(
				Usuario, UfSelecionada?.Codigo, cidade, SituacaoSelecionada?.Codigo, ClasseRiscoSelecionada?.Codigo, StatusSelecionado?.Codigo);
			if (sequencia != _sequenciaPesquisa)
				return;

			// A linha marcada como escolhida era da lista anterior; a escolha em si continua valendo.
			_todosClientes = resultado;
			foreach (var cliente in resultado)
				cliente.Selecionado = cliente.CodPessoaCliente == _clienteSelecionado?.CodPessoaCliente;
			FiltrarLista();
		});

	partial void OnFiltroPesquisaChanged(string value) => FiltrarLista();

	/// <summary>A cada tecla, sobre o que ja foi carregado.</summary>
	private void FiltrarLista()
	{
		var texto = FiltroPesquisa?.Trim() ?? string.Empty;

		if (IsModoGrupo)
		{
			var comparador = CultureInfo.InvariantCulture.CompareInfo;
			const CompareOptions opcoesComparacao = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
			Grupos = texto.Length == 0
				? _todosGrupos
				: _todosGrupos.Where(g =>
					comparador.IndexOf(g.Descricao ?? string.Empty, texto, opcoesComparacao) >= 0 ||
					comparador.IsPrefix(g.CodGrupoCliente, texto, opcoesComparacao)).ToList();
			return;
		}

		bool Contem(string? campo) => campo?.Contains(texto, StringComparison.CurrentCultureIgnoreCase) == true;
		Clientes = texto.Length == 0
			? _todosClientes
			: _todosClientes.Where(c => Contem(c.RazaoSocial) || Contem(c.NomeFantasia) || Contem(c.CNPJ) || Contem(c.Cidade)).ToList();
	}

	/// <summary>Segmento Cliente ("1") / Grupo ("2").</summary>
	[RelayCommand]
	private Task SelecionarTipoAsync(string tipo) => ProtegerAsync(async () =>
	{
		if (tipo == "2" != IsModoGrupo)
			await TrocarModoAsync(tipo == "2");
	});

	private Task TrocarModoAsync(bool grupo)
	{
		DesmarcarTodos();
		SelecionarLinha(null, null);
		_clientesDoGrupo = [];
		DefinirTabela(null);
		TabelasPreco = [];

		IsModoGrupo = grupo;
		FiltroPesquisa = string.Empty;
		return PesquisarAsync();
	}

	// ------------------------------------------------------------------ Escolha do cliente ou grupo

	private void SelecionarLinha(Cliente? cliente, GrupoCliente? grupo)
	{
		foreach (var item in _todosClientes)
			item.Selecionado = item == cliente;
		foreach (var item in _todosGrupos)
			item.Selecionado = item == grupo;

		_clienteSelecionado = cliente;
		_grupoSelecionado = grupo;
	}

	[RelayCommand]
	private Task SelecionarClienteAsync(Cliente cliente) => ProtegerAsync(async () =>
	{
		SelecionarLinha(cliente, null);
		await SugerirTabelaAsync(cliente);
	});

	/// <summary>A tabela do grupo e sugerida pelo primeiro cliente dele.</summary>
	[RelayCommand]
	private Task SelecionarGrupoAsync(GrupoCliente grupo) => ProtegerAsync(async () =>
	{
		SelecionarLinha(null, grupo);
		_clientesDoGrupo = [];
		var clientesDoGrupo = await _clienteService.BuscarClientesDoGrupoAsync(grupo.CodGrupoCliente, Usuario);
		if (grupo != _grupoSelecionado)
			return;

		_clientesDoGrupo = clientesDoGrupo;
		if (clientesDoGrupo.Count > 0)
			await SugerirTabelaAsync(clientesDoGrupo[0]);
	});

	private Cliente? ClienteDaTabela => IsModoGrupo ? _clientesDoGrupo.FirstOrDefault() : _clienteSelecionado;

	private async Task SugerirTabelaAsync(Cliente cliente)
	{
		var tabelas = await _tabelaPrecoService.BuscarTabelasDoClienteAsync(cliente.CodPessoaCliente);
		if (cliente != ClienteDaTabela)
			return;

		TabelasPreco = tabelas;
		DefinirTabela(tabelas.FirstOrDefault());
	}

	private void DefinirTabela(TabelaPreco? tabela)
	{
		_tabelaPreco = tabela;
		DescricaoTabelaPreco = tabela?.Descricao ?? Texto("CatalogoTabelaPreco");
	}

	[RelayCommand]
	private Task AbrirTabelaPrecoAsync()
	{
		if (ClienteDaTabela is null)
			return AvisarAsync(Texto("CatalogoMsgSelecioneClienteTabelaPreco"));

		PopupTabelaAberto = TabelasPreco.Count > 0;
		return Task.CompletedTask;
	}

	[RelayCommand]
	private void FecharTabelaPreco() => PopupTabelaAberto = false;

	[RelayCommand]
	private void SelecionarTabelaPreco(TabelaPreco tabela)
	{
		DefinirTabela(tabela);
		PopupTabelaAberto = false;
	}

	[RelayCommand]
	private Task AbrirInfoAsync(Cliente cliente) =>
		ProtegerAsync(async () => Info = await _clienteService.BuscarInfoAsync(cliente.CodPessoaCliente));

	[RelayCommand]
	private void FecharInfo() => Info = null;

	// ------------------------------------------------------------------ Combos

	private void AbrirOpcoes(IReadOnlyList<OpcaoFiltro> lista, Action<OpcaoFiltro> aoEscolher, bool largo = false)
	{
		_aoEscolherOpcao = aoEscolher;
		Opcoes = lista;
		PopupOpcoesLargo = largo;
		PopupOpcoesAberto = true;
	}

	/// <summary>Cada filtro escolhido ja refaz a consulta.</summary>
	private void AbrirFiltro(IReadOnlyList<OpcaoFiltro> lista, Action<OpcaoFiltro> aoEscolher, bool largo = false) =>
		AbrirOpcoes(lista, opcao =>
		{
			aoEscolher(opcao);
			_ = ProtegerAsync(PesquisarAsync);
		}, largo);

	[RelayCommand]
	private void SelecionarOpcao(OpcaoFiltro opcao)
	{
		PopupOpcoesAberto = false;
		_aoEscolherOpcao?.Invoke(opcao);
		_aoEscolherOpcao = null;
	}

	[RelayCommand]
	private void FecharOpcoes() => PopupOpcoesAberto = false;

	[RelayCommand]
	private void AbrirPreposto()
	{
		if (Prepostos.Count > 0)
			AbrirOpcoes(Prepostos, opcao => PrepostoSelecionado = opcao);
	}

	[RelayCommand]
	private Task AbrirUfAsync() => ProtegerAsync(() =>
	{
		AbrirOpcoes(_clienteService.ObterUFs(), uf => _ = ProtegerAsync(async () =>
		{
			UfSelecionada = uf;
			_cidades = uf.EhTodos ? null : await _clienteService.BuscarCidadesPorUFAsync(uf.Codigo);
			CidadeSelecionada = _cidades?.FirstOrDefault(c => c.EhTodos);
			await PesquisarAsync();
		}));
		return Task.CompletedTask;
	});

	[RelayCommand]
	private Task AbrirCidadeAsync()
	{
		if (_cidades is null)
			return AvisarAsync(Texto("NovoAtendMsgSelecioneUF"));

		AbrirFiltro(_cidades, opcao => CidadeSelecionada = opcao);
		return Task.CompletedTask;
	}

	[RelayCommand]
	private Task AbrirSituacaoAsync() =>
		ProtegerAsync(async () => AbrirFiltro(await _clienteService.BuscarSituacoesAsync(), opcao => SituacaoSelecionada = opcao));

	[RelayCommand]
	private Task AbrirClasseRiscoAsync() =>
		ProtegerAsync(async () => AbrirFiltro(await _clienteService.BuscarClassesRiscoAsync(), opcao => ClasseRiscoSelecionada = opcao, largo: true));

	[RelayCommand]
	private void AbrirStatus() => AbrirFiltro(_clienteService.ObterStatus(), opcao => StatusSelecionado = opcao);

	// ------------------------------------------------------------------ Rodape

	[RelayCommand]
	private void AlternarAtualizacao()
	{
		IsModoAtualizacao = !IsModoAtualizacao;
		if (!IsModoAtualizacao)
			DesmarcarTodos();
	}

	private void DesmarcarTodos()
	{
		foreach (var cliente in _todosClientes)
			cliente.Marcado = false;
		foreach (var grupo in _todosGrupos)
			grupo.Marcado = false;
	}

	[RelayCommand]
	private static void MarcarCliente(Cliente cliente) => cliente.Marcado = !cliente.Marcado;

	[RelayCommand]
	private static void MarcarGrupo(GrupoCliente grupo) => grupo.Marcado = !grupo.Marcado;

	/// <summary>"Transmitir Cliente", ou "Atualizar Selecionados" no modo de atualizacao.</summary>
	[RelayCommand]
	private Task TransmitirAsync() => IsModoAtualizacao ? ProtegerAsync(AtualizarSelecionadosAsync) : ProtegerAsync(TransmitirClientesAsync);

	/// <summary>Envia todos os cadastros em digitacao do aparelho, e nao so o da linha escolhida.</summary>
	private async Task TransmitirClientesAsync()
	{
		if (!await Dialogo.PerguntarAsync(Texto("NovoAtendMsgConfirmaTransmitir"), Texto("PegCadClienteBtnConfirmTransmitirTitulo"),
			Texto("PegCadClienteBtnSim"), Texto("PegCadClienteBtnNao")))
			return;

		var pendentes = await _transmissaoClienteService.BuscarPendentesAsync();
		if (pendentes.Count == 0)
		{
			await AvisarAsync(Texto("PegCadClienteMsgNenhumCadastro"), Texto("GlobalTituloAtencao"));
			return;
		}

		var mensagem = string.Empty;
		await ComEsperaAsync(Texto("GlobalMsgTransmitindoCadastros"), async () =>
		{
			try
			{
				mensagem = await _transmissaoClienteService.TransmitirAsync(pendentes);
			}
			catch (TransmissaoClienteException ex)
			{
				mensagem = ex.Message;
			}
		});

		await AvisarAsync(mensagem, Texto("PegCadClienteTransClienteTitulo"));
		await PesquisarAsync();
	}

	[RelayCommand]
	private Task NovoClienteAsync() => ProtegerAsync(async () =>
	{
		var pagina = _serviceProvider.GetRequiredService<Views.CadastroClienteNovoPage>();
		pagina.ViewModel.Fechada += PesquisarAsync;
		await Dialogo.AbrirModalAsync(pagina);
	});

	private async Task AtualizarSelecionadosAsync()
	{
		List<string> codigos;
		if (IsModoGrupo)
		{
			codigos = [];
			foreach (var grupo in _todosGrupos.Where(g => g.Marcado))
				codigos.AddRange((await _clienteService.BuscarClientesDoGrupoAsync(grupo.CodGrupoCliente, Usuario)).Select(c => c.CodPessoaCliente));
		}
		else
		{
			codigos = _todosClientes.Where(c => c.Marcado).Select(c => c.CodPessoaCliente).ToList();
		}

		if (codigos.Count == 0)
		{
			await AvisarAsync(Texto(IsModoGrupo ? "NovoAtendMsgSelecioneGrupoSit" : "NovoAtendMsgSelecioneClienteSit"), Texto("NovoAtendTituloSituacaoComercial"));
			return;
		}

		var atualizou = false;
		await ComEsperaAsync(Texto("NovoAtendMsgAtualizandoSit"), async () => atualizou = await _clienteService.AtualizarSituacaoComercialAsync(codigos));
		await AvisarAsync(Texto(atualizou ? "NovoAtendMsgAtualizacaoSucesso" : "NovoAtendMsgAtualizacaoErro"), Texto("NovoAtendTituloSituacaoComercial"));
		if (!atualizou)
			return;

		AlternarAtualizacao();
		if (IsModoGrupo)
			await TrocarModoAsync(false);
		else
			await PesquisarAsync();
	}

	// ------------------------------------------------------------------ Cancelar e salvar

	[RelayCommand]
	private void Cancelar() => Cancelado?.Invoke();

	[RelayCommand]
	private Task SalvarAsync() => ProtegerAsync(async () =>
	{
		var atendimento = IsModoGrupo ? await AbrirGrupoAsync() : await AbrirClienteAsync();
		if (atendimento is not null)
			AtendimentoAberto?.Invoke(atendimento);
	});

	private async Task<Atendimento?> AbrirClienteAsync()
	{
		// Refaz a leitura pela lista atual: a situacao pode ter mudado em "Atualizar Selecionados".
		var cliente = _todosClientes.FirstOrDefault(c => c.CodPessoaCliente == _clienteSelecionado?.CodPessoaCliente) ?? _clienteSelecionado;

		var motivo = cliente is null ? "NovoAtendMsgSelecioneCliente"
			: _tabelaPreco is null ? "NovoAtendMsgSelecioneTabela"
			: !cliente.Liberado ? "NovoAtendMsgClienteBloqueado"
			: null;
		if (motivo is not null)
		{
			await AvisarAsync(Texto(motivo));
			return null;
		}

		return await _atendimentoService.AbrirAtendimentoAsync(cliente!, _tabelaPreco!.CodTabelaPreco, Usuario);
	}

	/// <summary>So os clientes liberados do grupo entram no atendimento.</summary>
	private async Task<Atendimento?> AbrirGrupoAsync()
	{
		var liberados = _clientesDoGrupo.Where(c => c.Liberado).ToList();

		var motivo = _grupoSelecionado is null || _clientesDoGrupo.Count == 0 ? "EdicaoAtendimentoMsgSelecioneCliente"
			: _tabelaPreco is null ? "NovoAtendMsgSelecioneTabela"
			: liberados.Count == 0 ? "NovoAtendMsgClienteBloqueado"
			: null;
		if (motivo is not null)
		{
			await AvisarAsync(Texto(motivo));
			return null;
		}

		return await _atendimentoService.AbrirAtendimentoGrupoAsync(_grupoSelecionado!, liberados, _tabelaPreco!.CodTabelaPreco, Usuario);
	}
}
