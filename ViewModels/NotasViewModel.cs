using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Services.Pdf;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Negocio > Notas (NotasPage do PegadaMV).</summary>
public partial class NotasViewModel(SessaoService sessaoService, NotaFiscalService notaFiscalService, PedidoService pedidoService, ClienteService clienteService,
	IServiceProvider serviceProvider) : ObservableObject
{
	private NotaFiscal? _selecionada;

	/// <summary>A consulta que esta na tela foi de um cliente so.</summary>
	private bool _consultouCliente;

	[ObservableProperty] private IReadOnlyList<NotaFiscal> notas = [];
	[ObservableProperty] private TotaisNotas totais = TotaisNotas.Vazio;

	[ObservableProperty] private OpcaoFiltro? vendedor;
	[ObservableProperty] private OpcaoFiltro? grupo;
	[ObservableProperty] private OpcaoFiltro? cliente;
	[ObservableProperty] private OpcaoFiltro? situacao;
	[ObservableProperty] private string? numeroPedido;
	[ObservableProperty] private string? numeroNota;

	public FiltroPeriodo Emissao { get; } = new("PedidoTela_NotaFiscalTVC_PeriodoEmissao", fimNoFinalDoDia: true);

	public IndicadorEspera Espera { get; } = new();

	/// <summary>Abre a aba Titulos com os da nota.</summary>
	public Func<string, Task>? VerTitulosDaNota { get; set; }

	private Usuario Usuario => sessaoService.UsuarioLogado ?? throw new InvalidOperationException("Nenhum usuario logado.");

	private static string T(string chave) => Traducao.Instancia[chave];

	private static string? Limpo(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

	private static string? Codigo(OpcaoFiltro? opcao) => opcao is null or { EhTodos: true } ? null : opcao.Codigo;

	private Task CarregandoAsync(Func<Task> acao) => Espera.ExecutarAsync(T("GlobalMsgCarregandoDados"), acao);

	[RelayCommand]
	private Task ConsultarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		// O grupo "(TODOS)" conta como escolhido e libera a consulta de todos os clientes.
		if (Cliente is null && Grupo is null && await pedidoService.ExigeClienteAsync())
		{
			await Dialogo.AvisarAsync(T("PedidoTela_PedidoVC_HABBLOQ_CLIENTE"));
			return;
		}

		_selecionada = null;
		_consultouCliente = Cliente is not null;
		Notas = [];
		Totais = TotaisNotas.Vazio;
		await CarregandoAsync(async () =>
		{
			var lidas = await notaFiscalService.BuscarNotasAsync(new ConsultaNotas
			{
				EmissaoInicial = Emissao.Inicio,
				EmissaoFinal = Emissao.Fim,
				CodPessoaVendedor = Codigo(Vendedor),
				CodPessoaCliente = Codigo(Cliente),
				CodGrupoCliente = Codigo(Grupo),
				CodSituacao = Codigo(Situacao),
				NumeroPedido = Limpo(NumeroPedido),
				NumeroNota = Limpo(NumeroNota),
			}, Usuario);

			// A primeira nota ja vem escolhida.
			if (lidas.Count > 0)
				Tocar(lidas[0]);
			Notas = lidas;
			Totais = TotaisNotas.De(lidas);
		});

		if (Notas.Count == 0)
			await Dialogo.AvisarAsync(T("PedidoTela_PedidoVC_Retor_Consulta"), T("GlobalTituloAviso"));
	});

	[RelayCommand]
	private void Tocar(NotaFiscal nota)
	{
		if (_selecionada is not null)
			_selecionada.Destacado = false;
		nota.Destacado = true;
		_selecionada = nota;
	}

	[RelayCommand]
	private Task VerTitulosAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (string.IsNullOrEmpty(_selecionada?.NumeroNF))
			await Dialogo.AvisarAsync(T("NotasMsgSelecioneNota"), T("GlobalTituloAtencao"));
		else if (VerTitulosDaNota is not null)
			await VerTitulosDaNota(_selecionada.NumeroNF);
	});

	[RelayCommand]
	private Task ImprimirAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Notas.Count == 0)
		{
			await Dialogo.AvisarAsync(T("NotasMsgSemNotaImpressao"), T("GlobalTituloAtencao"));
			return;
		}

		var arquivo = string.Empty;
		await Espera.ExecutarAsync(T("GlobalMsgGerandoPdf"), async () => arquivo = await notaFiscalService.GerarPdfAsync(Notas, _consultouCliente, Usuario));
		await VisualizadorPdf.AbrirAsync(arquivo);
	});

	// ------------------------------------------------------------------ Filtros

	/// <summary>Fechar a lista sem tocar em nada mantem a escolha.</summary>
	private Task EscolherAsync(string todos, Func<Task<List<OpcaoFiltro>>> buscar, Action<OpcaoFiltro> aoEscolher) => Dialogo.ProtegerAsync(async () =>
	{
		List<OpcaoFiltro> opcoes = [];
		await CarregandoAsync(async () => opcoes = await buscar());
		opcoes.Insert(0, new OpcaoFiltro { Codigo = "-1", Descricao = todos });
		await SelecaoOpcoesPage.AbrirUnicaAsync(opcoes, aoEscolher);
	});

	[RelayCommand]
	private Task AbrirVendedorAsync() => EscolherAsync("(TODOS)", () => notaFiscalService.BuscarVendedoresAsync(Usuario), o => Vendedor = o);

	[RelayCommand]
	private Task AbrirGrupoAsync() => EscolherAsync("(TODOS)", () => pedidoService.BuscarGruposAsync(Usuario), o => Grupo = o);

	[RelayCommand]
	private Task AbrirSituacaoAsync() => EscolherAsync("Todas", notaFiscalService.BuscarSituacoesAsync, o => Situacao = o);

	[RelayCommand]
	private Task AbrirClienteAsync() => Dialogo.ProtegerAsync(() => Dialogo.AbrirModalAsync(new SelecaoClientePage(
		new SelecaoClienteViewModel(clienteService, pedidoService, serviceProvider, Usuario, escolhido =>
			Cliente = escolhido is null ? null : new OpcaoFiltro { Codigo = escolhido.CodPessoaCliente, Descricao = escolhido.RazaoSocial ?? string.Empty }))));
}
