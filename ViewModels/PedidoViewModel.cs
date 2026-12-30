using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Botoes do pedido escolhido.</summary>
public record AcoesPedido(bool Excel, bool Email, bool Copiar, bool Imprimir, bool VerCritica, bool Editar)
{
	public static AcoesPedido Para(Pedido? pedido)
	{
		if (pedido is null)
			return new(false, false, false, false, false, false);

		var imprime = pedido.TemPedido && (!pedido.Criticado || !pedido.EhProntaEntrega);
		var copia = pedido.Criticado || (!pedido.EhProntaEntrega && pedido.CodSituacaoPedido == SituacaoCarrinho.Digitacao);
		return new(pedido.TemPedido, imprime, copia, imprime, pedido.Criticado, pedido.Criticado);
	}
}

/// <summary>Contagem e somas da lista de pedidos.</summary>
public record TotaisPedidos(int Pedidos, int QtdItens, decimal Valor, int QtdFiltrada, decimal ValorFiltrado)
{
	public static readonly TotaisPedidos Zero = new(0, 0, 0, 0, 0);

	public static TotaisPedidos De(IReadOnlyCollection<Pedido> pedidos) => new(pedidos.Count,
		pedidos.Sum(p => p.QtdTotalItens), pedidos.Sum(p => p.ValorTotalItens), pedidos.Sum(p => p.QtdTotalItensFiltrados), pedidos.Sum(p => p.ValorTotalItensFiltrados));

	public string QtdTexto => Pedidos == 0 ? string.Empty : QtdItens.ToString();
	public string ValorTexto => FormatoCarrinho.Moeda(Valor);
	public string ValorFiltradoTexto => FormatoCarrinho.Moeda(ValorFiltrado);
}

/// <summary>Negocio > Pedido (PedidoPage do PegadaMV): pedidos do ERP e carrinhos, com os filtros e as acoes.</summary>
public partial class PedidoViewModel : ObservableObject
{
	private readonly SessaoService _sessaoService;
	private readonly PedidoService _pedidoService;
	private readonly CarrinhoTelaService _carrinhoTelaService;
	private readonly ClienteService _clienteService;
	private readonly RelatorioPedidoService _relatorioService;
	private readonly EmailPedidoService _emailService;
	private readonly PlanilhaPedidoService _planilhaService;
	private readonly IServiceProvider _serviceProvider;

	private Cliente? _cliente;
	private OpcaoFiltro? _grupo;
	private OpcaoFiltro? _vendedor;

	/// <summary>Filtro da lista mostrada; os itens seguem o mesmo.</summary>
	private ConsultaPedidos _consulta = new();

	[ObservableProperty]
	private IReadOnlyList<Pedido> pedidos = [];

	[ObservableProperty]
	private IReadOnlyList<ItemPedido> itens = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Acoes))]
	private Pedido? pedidoSelecionado;

	[ObservableProperty]
	private ItemPedido? itemSelecionado;

	[ObservableProperty]
	private TotaisPedidos totais = TotaisPedidos.Zero;

	[ObservableProperty]
	private bool totaisFiltradosVisiveis;

	[ObservableProperty]
	private bool filtroAtivo;

	[ObservableProperty]
	private bool todosMarcados;

	[ObservableProperty]
	private bool painelFiltrosAberto;

	[ObservableProperty]
	private InformacoesPedido? informacoes;

	[ObservableProperty] private string tituloVendedor = T("PedidoTela_PedidoVC_Vendedor");
	[ObservableProperty] private string tituloGrupo = T("PedidoTela_PedidoVC_Grupo");
	[ObservableProperty] private string tituloCliente = T("PedidoTela_PedidoVC_Cliente");

	[ObservableProperty] private string? ordemCompra;
	[ObservableProperty] private string? notaFiscal;
	[ObservableProperty] private string? numero;
	[ObservableProperty] private string? referencia;

	public PedidoViewModel(SessaoService sessaoService, PedidoService pedidoService, CarrinhoTelaService carrinhoTelaService, ClienteService clienteService,
		RelatorioPedidoService relatorioService, EmailPedidoService emailService, PlanilhaPedidoService planilhaService, IServiceProvider serviceProvider)
	{
		_sessaoService = sessaoService;
		_pedidoService = pedidoService;
		_carrinhoTelaService = carrinhoTelaService;
		_clienteService = clienteService;
		_relatorioService = relatorioService;
		_emailService = emailService;
		_planilhaService = planilhaService;
		_serviceProvider = serviceProvider;
	}

	public IndicadorEspera Espera { get; } = new();

	public AcoesPedido Acoes => AcoesPedido.Para(PedidoSelecionado);

	public FiltroPeriodo Emissao { get; } = new("PedidoTela_PedidoVC_Emissao", fimNoFinalDoDia: true);
	public FiltroPeriodo Entrega { get; } = new("PedidoTela_PedidoVC_Entrega", fimNoFinalDoDia: false);
	public FiltroPeriodo Cadastro { get; } = new("PedidoTela_FiltroPedido_cadastro", fimNoFinalDoDia: true);

	public FiltroMultiplo Situacao { get; } = new("PedidoTela_Global_Situacao");
	public FiltroMultiplo Tipo { get; } = new("PedidoTela_CarrinhoTB_Tipo");

	/// <summary>Niveis de produto, pelo codigo em TBT_NIVEL, na ordem do painel.</summary>
	public IReadOnlyList<(string Codigo, FiltroMultiplo Filtro)> Niveis { get; } =
	[
		("3", new("PedidoTela_FiltroPedido_grupoSegment")),
		("4", new("PedidoTela_PE_Segmento")),
		("1", new("PedidoTela_PEVC_Genero")),
		("2", new("PedidoTela_PEVC_Publico")),
		("6", new("PedidoTela_PE_Linha")),
	];

	private Usuario Usuario => _sessaoService.UsuarioLogado ?? throw new InvalidOperationException("Nenhum usuario logado.");

	/// <summary>So o vendedor filtra por vendedor, como no PegadaIOS.</summary>
	public bool VendedorHabilitado => _sessaoService.UsuarioLogado?.CodTipoPessoa == "3";

	private List<Pedido> Marcados => Pedidos.Where(p => p.Marcado).ToList();

	private static string T(string chave) => Traducao.Instancia[chave];

	private static Task AtencaoAsync(string chave) => Dialogo.AvisarAsync(T(chave), T("GlobalTituloAtencao"));

	private Task CarregandoAsync(Func<Task> acao) => Espera.ExecutarAsync(T("PedidoPageVMMessgeCarregandoDados"), acao);

	// ------------------------------------------------------------------ Consulta

	private static string? Limpo(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

	private ConsultaPedidos MontarConsulta() => new()
	{
		EmissaoInicial = Emissao.Inicio,
		EmissaoFinal = Emissao.Fim,
		EntregaInicial = Entrega.Inicio,
		EntregaFinal = Entrega.Fim,
		CadastroInicial = Cadastro.Inicio,
		CadastroFinal = Cadastro.Fim,
		OrdemCompra = Limpo(OrdemCompra),
		NotaFiscal = Limpo(NotaFiscal),
		Numero = Limpo(Numero),
		Referencia = Limpo(Referencia),
		CodPessoaCliente = _cliente?.CodPessoaCliente,
		CodGrupoCliente = _grupo?.Codigo,
		CodPessoaVendedor = _vendedor?.Codigo,
		Situacoes = [.. Situacao.Codigos],
		Tipos = [.. Tipo.Codigos],
		Niveis = Niveis.Where(n => n.Filtro.Codigos.Count > 0).ToDictionary(n => n.Codigo, n => (IReadOnlyList<string>)[.. n.Filtro.Codigos]),
	};

	[RelayCommand]
	private Task ConsultarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		PainelFiltrosAberto = false;
		var consulta = MontarConsulta();
		if (consulta is { CodPessoaCliente: null, CodGrupoCliente: null } && await _pedidoService.ExigeClienteAsync())
		{
			LimparLista();
			await Dialogo.AvisarAsync(T("PedidoTela_PedidoVC_HABBLOQ_CLIENTE"));
			return;
		}

		await ConsultarAsync(consulta);
	});

	/// <summary>Situacao 99 com os outros filtros; nao exige cliente.</summary>
	[RelayCommand]
	private Task BuscarCriticadosAsync() =>
		Dialogo.ProtegerAsync(() => ConsultarAsync(MontarConsulta() with { Situacoes = [SituacaoCarrinho.Criticado] }));

	private void LimparLista()
	{
		Pedidos = [];
		Selecionar(null);
		Totais = TotaisPedidos.Zero;
		TodosMarcados = false;
	}

	private async Task ConsultarAsync(ConsultaPedidos consulta)
	{
		LimparLista();
		_consulta = consulta;
		await CarregandoAsync(async () =>
		{
			var pedidosLidos = await _pedidoService.BuscarPedidosAsync(consulta, Usuario);
			Pedidos = pedidosLidos;
			Totais = TotaisPedidos.De(pedidosLidos);

			TotaisFiltradosVisiveis = consulta.Situacoes.Count > 0 || consulta.Niveis.Count > 0 || consulta.Referencia is not null;
			FiltroAtivo = TotaisFiltradosVisiveis || (consulta.EmissaoInicial ?? consulta.EmissaoFinal ?? consulta.EntregaInicial ?? consulta.EntregaFinal
				?? consulta.CadastroInicial ?? consulta.CadastroFinal) is not null || (consulta.OrdemCompra ?? consulta.Numero ?? consulta.NotaFiscal) is not null;

			if (pedidosLidos.Count > 0)
				await AbrirPedidoAsync(pedidosLidos[0]);
		});

		if (Pedidos.Count == 0)
			await Dialogo.AvisarAsync(T("PedidoPageVMMessgeNaoEncontradosFiltros"));
	}

	private void Selecionar(Pedido? pedido)
	{
		if (PedidoSelecionado is { } anterior)
			anterior.Destacado = false;
		if (pedido is not null)
			pedido.Destacado = true;

		PedidoSelecionado = pedido;
		Itens = [];
		DestacarItem(null);
	}

	private void DestacarItem(ItemPedido? item)
	{
		if (ItemSelecionado is { } anterior)
			anterior.Destacado = false;
		if (item is not null)
			item.Destacado = true;
		ItemSelecionado = item;
	}

	private async Task AbrirPedidoAsync(Pedido pedido)
	{
		Selecionar(pedido);
		var lidos = await _pedidoService.BuscarItensAsync(pedido, _consulta, Usuario);

		// Outro pedido foi tocado durante a leitura.
		if (pedido != PedidoSelecionado)
			return;

		Itens = lidos;
		DestacarItem(lidos.FirstOrDefault());
	}

	[RelayCommand(AllowConcurrentExecutions = true)]
	private Task TocarPedidoAsync(Pedido pedido) => Dialogo.ProtegerAsync(() => AbrirPedidoAsync(pedido));

	[RelayCommand]
	private void TocarItem(ItemPedido item) => DestacarItem(item);

	[RelayCommand]
	private void MarcarPedido(Pedido pedido)
	{
		pedido.Marcado = !pedido.Marcado;
		TodosMarcados = Pedidos.All(p => p.Marcado);
	}

	[RelayCommand]
	private void MarcarTodos()
	{
		TodosMarcados = !TodosMarcados;
		foreach (var pedido in Pedidos)
			pedido.Marcado = TodosMarcados;
	}

	[RelayCommand]
	private Task AbrirInformacoesAsync(Pedido pedido) => Dialogo.ProtegerAsync(async () =>
	{
		if (pedido != PedidoSelecionado)
			await AbrirPedidoAsync(pedido);
		Informacoes = await _pedidoService.BuscarInformacoesAsync(pedido);
	});

	[RelayCommand]
	private void FecharInformacoes() => Informacoes = null;

	// ------------------------------------------------------------------ Filtros

	[RelayCommand]
	private void AbrirPainelFiltros() => PainelFiltrosAberto = true;

	[RelayCommand]
	private void FecharPainelFiltros() => PainelFiltrosAberto = false;

	/// <summary>So o painel: cliente, grupo e vendedor continuam.</summary>
	[RelayCommand]
	private void LimparFiltros()
	{
		foreach (var periodo in new[] { Emissao, Entrega, Cadastro })
			periodo.Limpar();
		foreach (var filtro in Niveis.Select(n => n.Filtro).Append(Situacao).Append(Tipo))
			filtro.Limpar();
		OrdemCompra = NotaFiscal = Numero = Referencia = null;
	}

	[RelayCommand]
	private Task AbrirFiltroAsync(FiltroMultiplo filtro) => Dialogo.ProtegerAsync(async () =>
	{
		List<OpcaoFiltro> opcoes = [];
		await CarregandoAsync(async () => opcoes = filtro == Situacao ? await _pedidoService.BuscarSituacoesAsync(MontarConsulta(), Usuario)
			: filtro == Tipo ? await _pedidoService.BuscarTiposAsync()
			: await _pedidoService.BuscarNivelAsync(Niveis.First(n => n.Filtro == filtro).Codigo));
		await filtro.AbrirAsync(opcoes);
	});

	[RelayCommand]
	private Task AbrirVendedorAsync() => Dialogo.ProtegerAsync(async () =>
	{
		List<OpcaoFiltro> opcoes = [];
		await CarregandoAsync(async () => opcoes = await _pedidoService.BuscarVendedoresAsync(Usuario));
		opcoes.Insert(0, new OpcaoFiltro { Codigo = "-1", Descricao = T("PedidoTela_Global_Todos") });
		await SelecaoOpcoesPage.AbrirUnicaAsync(opcoes, opcao =>
		{
			_vendedor = opcao.EhTodos ? null : opcao;
			TituloVendedor = Titulo("PedidoTela_PedidoVC_Vendedor", _vendedor?.Descricao);
		});
	});

	[RelayCommand]
	private Task AbrirGrupoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		List<OpcaoFiltro> opcoes = [];
		await CarregandoAsync(async () => opcoes = await _pedidoService.BuscarGruposAsync(Usuario));
		opcoes.Insert(0, new OpcaoFiltro { Codigo = "-1", Descricao = "(TODOS)" });
		await SelecaoOpcoesPage.AbrirUnicaAsync(opcoes, opcao =>
		{
			_grupo = opcao.EhTodos ? null : opcao;
			TituloGrupo = Titulo("PedidoTela_PedidoVC_Grupo", _grupo?.Descricao);
		});
	});

	private static string Titulo(string chave, string? escolhido) => escolhido is null ? T(chave) : $"{T(chave)}\n{escolhido}";

	[RelayCommand]
	private Task AbrirClienteAsync() => Dialogo.ProtegerAsync(() => Dialogo.AbrirModalAsync(new SelecaoClientePage(
		new SelecaoClienteViewModel(_clienteService, _pedidoService, _serviceProvider, Usuario, cliente =>
		{
			_cliente = cliente;
			TituloCliente = Titulo("PedidoTela_PedidoVC_Cliente", cliente?.RazaoSocial ?? T("PedidoTela_Global_Todos"));
		}))));

	// ------------------------------------------------------------------ Acoes

	[RelayCommand]
	private Task VisualizarDescontoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (PedidoSelecionado is not { } pedido || ItemSelecionado is not { } item)
			return;

		var descontos = pedido.EhDoErp
			? new DescontosItem(PedidoService.LerPercentuais(item.Descontos))
			: new DescontosItem((await _carrinhoTelaService.BuscarItensAsync(pedido.CodCarrinho)).First(i => i.CodItemCarrinho.ToString() == item.CodItemPedido),
				await _carrinhoTelaService.BuscarDescontosAsync(pedido.CodCarrinho));
		await Dialogo.AbrirModalAsync(new DescontoItemPage(descontos));
	});

	[RelayCommand]
	private Task VerCriticaAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (PedidoSelecionado is not { Criticado: true } pedido)
		{
			await Dialogo.AvisarAsync(T("PedidoPageVMMessageSelecionarPedidoCriticado"));
			return;
		}

		var criticas = await _carrinhoTelaService.BuscarCriticasAsync(pedido.CodCarrinho);
		if (criticas.Count == 0)
			await Dialogo.AvisarAsync(T("PedidoPageVMMessageCriticaNaoBaixada"));
		else
			await Dialogo.AbrirModalAsync(new CriticaCarrinhoPage(pedido, criticas));
	});

	[RelayCommand]
	private Task CopiarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (PedidoSelecionado is not { } pedido)
		{
			await Dialogo.AvisarAsync(T("PedidoPageVMMessageSelecionarUmPedidoCopia"));
			return;
		}

		await Dialogo.AbrirModalAsync(new CopiaPedidoPage(new CopiaPedidoViewModel(_clienteService, _carrinhoTelaService, _sessaoService, pedido, () =>
		{
			_sessaoService.AvisarCarrinhosAlterados();
			return Task.CompletedTask;
		})));
	});

	[RelayCommand]
	private Task ImprimirAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = Marcados;
		if (marcados.Count == 0)
			await AtencaoAsync("PedidoTela_PedidoVC_SelecPedidoPImprimir");
		else
			await Dialogo.AbrirModalAsync(new ImpressaoCarrinhoPage(new ImpressaoCarrinhoViewModel(_relatorioService, _emailService, marcados, Espera.ExecutarAsync)));
	});

	[RelayCommand]
	private Task EnviarEmailAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = Marcados;
		if (marcados.Count == 0)
			await AtencaoAsync("PedidoTela_CarrinhoTBCell_carrinho_ParaEnvio");
		else if (!MesmoDestinatario(marcados))
			await AtencaoAsync("PedidoTela_CarrinhoTB_envioEmailMulti");
		else
			await _emailService.AbrirAsync(marcados, Espera.ExecutarAsync);
	});

	/// <summary>Um e-mail so para o mesmo cliente ou o mesmo grupo.</summary>
	private static bool MesmoDestinatario(List<Pedido> pedidos) =>
		pedidos.All(p => p.CodPessoaCliente == pedidos[0].CodPessoaCliente)
		|| (!string.IsNullOrWhiteSpace(pedidos[0].CodGrupoCliente) && pedidos.All(p => p.CodGrupoCliente == pedidos[0].CodGrupoCliente));

	[RelayCommand]
	private Task EnviarPlanilhaAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = Marcados;
		if (marcados.Count == 0)
			await AtencaoAsync("PedidoTela_CarrinhoTBCell_carrinho_ParaEnvio");
		else
			await Dialogo.AbrirModalAsync(new EnvioPlanilhaPedidoPage(_planilhaService, marcados));
	});

	/// <summary>O criticado volta a ser carrinho em digitacao, com o conteudo que esta no servidor.</summary>
	[RelayCommand]
	private Task EditarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (PedidoSelecionado is not { } pedido || !PedidoService.PodeEditar(pedido.CodSituacaoPedido))
		{
			await Dialogo.AvisarAsync(T("PedidoPageVMMessageSelecionarPedidoCriticadoPAlterrar"));
			return;
		}

		if (pedido.CodUsuario != Usuario.CodUsuario && Usuario.CodTipoPessoa is not ("1" or "2"))
		{
			var login = await _pedidoService.BuscarLoginAsync(pedido.CodUsuario ?? 0);
			await Dialogo.AvisarAsync(login is null ? T("PedidoMsgAlterarNaoCriadoUsuarioLogado") : string.Format(T("PedidoMsgAlterarCriadoPorOutroUsuario"), login));
			return;
		}

		var atualizado = false;
		await CarregandoAsync(async () => atualizado = await _pedidoService.AtualizarDoServidorAsync(pedido));
		if (!atualizado)
		{
			await Dialogo.AvisarAsync(string.Format(T("PedidoMsgErroBuscarCarrinhoServidor"), pedido.CodCarrinho));
			return;
		}

		var gravado = await _pedidoService.BuscarSituacaoAsync(pedido.CodCarrinho);
		if (!PedidoService.PodeEditar(gravado?.Situacao))
		{
			await Dialogo.AvisarAsync(T("PedidoMsgSituacaoServidorNaoPermiteAlterar"));
			return;
		}

		if (gravado!.QtdItens < gravado.QtdTotal)
		{
			await Dialogo.AvisarAsync(string.Format(T("PedidoMsgCarrinhoIncompletoSincronizacao"), pedido.CodCarrinho));
			return;
		}

		_sessaoService.AtendimentoAtual = await _pedidoService.ReabrirAsync(pedido, gravado.Situacao!, Usuario);
		await Dialogo.AvisarAsync(T("PedidoPageVMMessageCarrinhoAlterado"));
		await ConsultarAsync(_consulta);
	});
}
