using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Negocio > Titulos (TitulosPage do PegadaMV).</summary>
public partial class TitulosViewModel(SessaoService sessaoService, TituloService tituloService, PedidoService pedidoService, ClienteService clienteService,
	IServiceProvider serviceProvider) : ObservableObject
{
	private const string Aberto = "1";

	private Titulo? _selecionado;

	[ObservableProperty] private IReadOnlyList<Titulo> titulos = [];
	[ObservableProperty] private TotaisTitulos? totais;

	/// <summary>Como no PegadaMV, o usuario escolhido aparece no botao mas nao entra na consulta.</summary>
	[ObservableProperty] private OpcaoFiltro? vendedor;
	[ObservableProperty] private OpcaoFiltro? cliente;
	[ObservableProperty] private OpcaoFiltro? grupo;
	[ObservableProperty] private OpcaoFiltro? situacao = new() { Codigo = Aberto, Descricao = T("TitulosSituacaoAberto") };
	[ObservableProperty] private OpcaoFiltro? tipoDocumento;
	[ObservableProperty] private OpcaoFiltro? portador;
	[ObservableProperty] private string? numeroTitulo;
	[ObservableProperty] private string? notaFiscal;

	public FiltroPeriodo Emissao { get; } = new("NegociosTitulosLblCheckBoxEmi", fimNoFinalDoDia: true);
	public FiltroPeriodo Vencimento { get; } = new("NegociosTitulosLblCheckBoxData", fimNoFinalDoDia: true);

	public IndicadorEspera Espera { get; } = new();

	private Usuario Usuario => sessaoService.UsuarioLogado ?? throw new InvalidOperationException("Nenhum usuario logado.");

	private static string T(string chave) => Traducao.Instancia[chave];

	private static string? Limpo(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

	private static string? Codigo(OpcaoFiltro? opcao) => opcao is null or { EhTodos: true } ? null : opcao.Codigo;

	private Task CarregandoAsync(Func<Task> acao) => Espera.ExecutarAsync(T("GlobalMsgCarregandoDados"), acao);

	private ConsultaTitulos MontarConsulta() => new()
	{
		EmissaoInicial = Emissao.Inicio,
		EmissaoFinal = Emissao.Fim,
		VencimentoInicial = Vencimento.Inicio,
		VencimentoFinal = Vencimento.Fim,
		CodPessoaCliente = Codigo(Cliente),
		CodGrupoCliente = Codigo(Grupo),
		CodSituacao = Codigo(Situacao),
		TipoDocumento = Codigo(TipoDocumento),
		CodPortador = Codigo(Portador),
		NumeroTitulo = Limpo(NumeroTitulo),
		NotaFiscal = Limpo(NotaFiscal),
	};

	[RelayCommand]
	private Task ConsultarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		// O grupo "(TODOS)" conta como escolhido e libera a consulta de todos os clientes.
		if (Cliente is null && Grupo is null && await pedidoService.ExigeClienteAsync())
		{
			await Dialogo.AvisarAsync(T("PedidoTela_PedidoVC_HABBLOQ_CLIENTE"));
			return;
		}

		await PesquisarAsync();
	});

	/// <summary>Titulos da nota, em qualquer situacao e sem exigir cliente; os outros filtros continuam valendo.</summary>
	public Task ConsultarPorNotaAsync(string numeroNota) => Dialogo.ProtegerAsync(async () =>
	{
		NotaFiscal = numeroNota;
		Situacao = new() { Codigo = "-1", Descricao = "Todos" };
		await PesquisarAsync();
		if (Titulos.Count == 0)
			await Dialogo.AvisarAsync(T("PedidoTela_PedidoVC_Retor_Consulta"), T("GlobalTituloAviso"));
	});

	private async Task PesquisarAsync()
	{
		_selecionado = null;
		Titulos = [];
		Totais = null;
		await CarregandoAsync(async () =>
		{
			var lidos = await tituloService.BuscarTitulosAsync(MontarConsulta(), Usuario);
			Titulos = lidos;
			Totais = lidos.Count == 0 ? null : TotaisTitulos.De(lidos);
		});
	}

	[RelayCommand]
	private void Tocar(Titulo titulo)
	{
		if (_selecionado is not null)
			_selecionado.Destacado = false;
		titulo.Destacado = true;
		_selecionado = titulo;
	}

	// ------------------------------------------------------------------ Filtros

	/// <summary>Fechar a lista sem tocar em nada mantem a escolha.</summary>
	private Task EscolherAsync(Func<Task<List<OpcaoFiltro>>> buscar, Action<OpcaoFiltro> aoEscolher) => Dialogo.ProtegerAsync(async () =>
	{
		List<OpcaoFiltro> opcoes = [];
		await CarregandoAsync(async () => opcoes = await buscar());
		opcoes.Insert(0, new OpcaoFiltro { Codigo = "-1", Descricao = "(TODOS)" });
		await SelecaoOpcoesPage.AbrirUnicaAsync(opcoes, aoEscolher);
	});

	[RelayCommand]
	private Task AbrirVendedorAsync() => EscolherAsync(() => tituloService.BuscarVendedoresAsync(MontarConsulta(), Usuario), o => Vendedor = o);

	[RelayCommand]
	private Task AbrirGrupoAsync() => EscolherAsync(() => tituloService.BuscarGruposAsync(MontarConsulta(), Usuario), o => Grupo = o);

	[RelayCommand]
	private Task AbrirSituacaoAsync() => EscolherAsync(tituloService.BuscarSituacoesAsync, o => Situacao = o);

	[RelayCommand]
	private Task AbrirTipoDocumentoAsync() => EscolherAsync(() => tituloService.BuscarTiposDocumentoAsync(MontarConsulta(), Usuario), o => TipoDocumento = o);

	[RelayCommand]
	private Task AbrirPortadorAsync() => EscolherAsync(() => tituloService.BuscarPortadoresAsync(MontarConsulta(), Usuario), o => Portador = o);

	[RelayCommand]
	private Task AbrirClienteAsync() => Dialogo.ProtegerAsync(() => Dialogo.AbrirModalAsync(new SelecaoClientePage(
		new SelecaoClienteViewModel(clienteService, pedidoService, serviceProvider, Usuario, escolhido =>
			Cliente = escolhido is null ? null : new OpcaoFiltro { Codigo = escolhido.CodPessoaCliente, Descricao = escolhido.RazaoSocial ?? string.Empty }))));
}
