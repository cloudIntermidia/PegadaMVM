using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Services.Pdf;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>
/// "Selecao de Cliente". No filtro de outra tela, Limpar fecha e aoEscolher recebe null; com limparSoFiltros a lista
/// continua aberta, so sem os filtros.
/// </summary>
public partial class SelecaoClienteViewModel(ClienteService clienteService, PedidoService pedidoService, IServiceProvider serviceProvider, Usuario usuario,
	Action<Cliente?> aoEscolher, bool limparSoFiltros = false) : ObservableObject
{
	private List<Cliente> _todos = [];
	private Cliente? _selecionado;
	private int _sequenciaPesquisa;

	[ObservableProperty] private IReadOnlyList<Cliente> clientes = [];
	[ObservableProperty] private string? pesquisa;
	[ObservableProperty] private InfoCliente? info;

	[ObservableProperty] private OpcaoFiltro? uf;
	[ObservableProperty] private OpcaoFiltro? cidade;
	[ObservableProperty] private OpcaoFiltro? situacao;
	[ObservableProperty] private OpcaoFiltro? classeRisco;
	[ObservableProperty] private OpcaoFiltro? status;
	[ObservableProperty] private OpcaoFiltro? grupo;

	[ObservableProperty] [NotifyPropertyChangedFor(nameof(TextoInicio), nameof(CorInicio))] private DateTime? cadastroInicial;
	[ObservableProperty] [NotifyPropertyChangedFor(nameof(TextoFim), nameof(CorFim))] private DateTime? cadastroFinal;

	public string TextoInicio => CadastroInicial?.ToString("dd-MM-yyyy") ?? T("SelecaoClienteBtnInicio");
	public Color CorInicio => CorData(CadastroInicial);
	public Color CorFim => CorData(CadastroFinal);
	private static Color CorData(DateTime? data) => data is null ? Color.FromArgb("#C7C7CC") : Colors.Black;
	public string TextoFim => CadastroFinal?.ToString("dd-MM-yyyy") ?? T("SelecaoClienteBtnFim");

	public IndicadorEspera Espera { get; } = new();

	private static string T(string chave) => Traducao.Instancia[chave];

	// ------------------------------------------------------------------ Lista

	[RelayCommand(AllowConcurrentExecutions = true)]
	private Task CarregarAsync() => Dialogo.ProtegerAsync(() => Espera.ExecutarAsync("Carregando dados de clientes", async () =>
	{
		var sequencia = ++_sequenciaPesquisa;
		// A cidade e gravada por nome no endereco, por isso vai a descricao.
		var lidos = await clienteService.BuscarClientesAsync(usuario, Uf?.Codigo, Cidade is null or { EhTodos: true } ? null : Cidade.Descricao,
			Situacao?.Codigo, ClasseRisco?.Codigo, Status?.Codigo, Grupo?.Codigo, CadastroInicial, CadastroFinal);
		if (sequencia != _sequenciaPesquisa)
			return;

		_todos = lidos;
		foreach (var cliente in lidos)
			cliente.Selecionado = cliente.CodPessoaCliente == _selecionado?.CodPessoaCliente;
		Filtrar();
	}));

	partial void OnPesquisaChanged(string? value) => Filtrar();

	private void Filtrar()
	{
		var texto = Pesquisa?.Trim() ?? string.Empty;
		bool Contem(string? campo) => campo?.Contains(texto, StringComparison.CurrentCultureIgnoreCase) == true;
		Clientes = texto.Length == 0
			? _todos
			: _todos.Where(c => Contem(c.RazaoSocial) || Contem(c.NomeFantasia) || Contem(c.CNPJ) || Contem(c.Cidade)).ToList();
	}

	[RelayCommand]
	private void Selecionar(Cliente cliente)
	{
		foreach (var item in _todos)
			item.Selecionado = item == cliente;
		_selecionado = cliente;
	}

	[RelayCommand]
	private Task AbrirInfoAsync(Cliente cliente) => Dialogo.ProtegerAsync(async () =>
	{
		Selecionar(cliente);
		Info = await clienteService.BuscarInfoAsync(cliente.CodPessoaCliente);
	});

	[RelayCommand]
	private void FecharInfo() => Info = null;

	// ------------------------------------------------------------------ Filtros

	/// <summary>Cada filtro escolhido refaz a consulta.</summary>
	private Task AbrirAsync(IReadOnlyList<OpcaoFiltro> opcoes, Action<OpcaoFiltro> definir) => SelecaoOpcoesPage.AbrirUnicaAsync(opcoes, opcao =>
	{
		definir(opcao);
		CarregarCommand.Execute(null);
	});

	[RelayCommand]
	private Task AbrirUfAsync() => Dialogo.ProtegerAsync(() => AbrirAsync(clienteService.ObterUFs(), opcao =>
	{
		Uf = opcao;
		Cidade = null;
	}));

	[RelayCommand]
	private Task AbrirCidadeAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Uf is null or { EhTodos: true })
			await Dialogo.AvisarAsync("Selecione uma UF para buscar por Cidade!");
		else
			await AbrirAsync(await clienteService.BuscarCidadesPorUFAsync(Uf.Codigo), opcao => Cidade = opcao);
	});

	[RelayCommand]
	private Task AbrirSituacaoAsync() => Dialogo.ProtegerAsync(async () => await AbrirAsync(await clienteService.BuscarSituacoesAsync(), opcao => Situacao = opcao));

	[RelayCommand]
	private Task AbrirClasseRiscoAsync() => Dialogo.ProtegerAsync(async () => await AbrirAsync(await clienteService.BuscarClassesRiscoAsync(), opcao => ClasseRisco = opcao));

	[RelayCommand]
	private Task AbrirStatusAsync() => Dialogo.ProtegerAsync(() => AbrirAsync(clienteService.ObterStatus(), opcao => Status = opcao));

	[RelayCommand]
	private Task AbrirGrupoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var grupos = await pedidoService.BuscarGruposAsync(usuario);
		grupos.Insert(0, new OpcaoFiltro { Codigo = "-1", Descricao = T("PedidoTela_Global_Todos") });
		await AbrirAsync(grupos, opcao => Grupo = opcao);
	});

	partial void OnCadastroInicialChanged(DateTime? value) => CarregarCommand.Execute(null);

	partial void OnCadastroFinalChanged(DateTime? value) => CarregarCommand.Execute(null);

	// ------------------------------------------------------------------ Botoes

	[RelayCommand]
	private static Task CancelarAsync() => Dialogo.FecharModalAsync();

	[RelayCommand]
	private async Task ConfirmarAsync()
	{
		if (_selecionado is null)
		{
			await Dialogo.AvisarAsync("Selecione o cliente primeiro");
			return;
		}

		aoEscolher(_selecionado);
		await Dialogo.FecharModalAsync();
	}

	[RelayCommand]
	private async Task LimparAsync()
	{
		if (limparSoFiltros)
		{
			Uf = Cidade = Situacao = ClasseRisco = Status = Grupo = null;
			CadastroInicial = CadastroFinal = null;
			CarregarCommand.Execute(null);
			return;
		}

		aoEscolher(null);
		await Dialogo.FecharModalAsync();
	}

	[RelayCommand]
	private Task NovoClienteAsync() => Dialogo.ProtegerAsync(async () =>
	{
		await Dialogo.FecharModalAsync();
		await Dialogo.AbrirModalAsync(serviceProvider.GetRequiredService<CadastroClienteNovoPage>());
	});

	[RelayCommand]
	private Task ImprimirAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Clientes.Count == 0)
		{
			await Dialogo.AvisarAsync("Nenhum cliente para imprimir.");
			return;
		}

		var arquivo = Path.Combine(FileSystem.CacheDirectory, $"RelatorioClientes_{DateTime.Now:ddMMyyyy_HHmmss}.pdf");
		await Espera.ExecutarAsync(T("GlobalMsgGerandoPdf"), () => Task.Run(() => RelatorioClientesPdf.Gerar(arquivo, Clientes, T)));
		await VisualizadorPdf.AbrirAsync(arquivo);
	});
}
