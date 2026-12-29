using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Botoes do carrinho; escondidos ate um carrinho ser tocado ou marcado.</summary>
public record AcoesCarrinho(bool Copiar, bool VerCritica, bool Fechamento, bool Transmitir, bool Cancelar, bool Imprimir, bool Email, string TextoTransmitir)
{
	public static AcoesCarrinho Para(Carrinho? carrinho)
	{
		var situacao = carrinho?.CodSituacaoPedido;
		var digitacao = situacao is SituacaoCarrinho.Digitacao or SituacaoCarrinho.Criticado;
		var alguma = digitacao || situacao is SituacaoCarrinho.ClienteEmAnalise or SituacaoCarrinho.EmProcessamento;
		return new AcoesCarrinho(alguma && !carrinho!.EhProntaEntrega, situacao == SituacaoCarrinho.Criticado, digitacao, alguma, digitacao, alguma, alguma,
			situacao == SituacaoCarrinho.ClienteEmAnalise ? "Atualizar" : Traducao.Instancia["CarrinhoBtnTransmitir"]);
	}
}

/// <summary>Botoes do item.</summary>
public record AcoesItem(bool EditarPreco, bool VisualizarDesconto, bool EditarLoja, bool Excluir, bool Editar, bool Desmembrar)
{
	public static readonly AcoesItem Nenhuma = new(false, false, false, false, false, false);
}

/// <summary>Aba Carrinho (CarrinhoPage do PegadaMV): carrinhos em digitacao e criticados do atendimento em uso.</summary>
public partial class CarrinhoViewModel : ObservableObject
{
	private readonly SessaoService _sessaoService;
	private readonly AtendimentoService _atendimentoService;
	private readonly CarrinhoService _carrinhoService;
	private readonly CarrinhoTelaService _telaService;
	private readonly EdicaoItemCarrinhoService _edicaoService;
	private readonly FechamentoService _fechamentoService;
	private readonly ContatoService _contatoService;
	private readonly ClienteService _clienteService;
	private readonly TransmissaoPedidoService _transmissaoService;
	private readonly RelatorioPedidoService _relatorioService;
	private readonly EmailPedidoService _emailService;
	private readonly IServiceProvider _serviceProvider;

	private bool _telaVisivel;
	private bool _carregando;
	private bool _recarregar;
	private bool _itemTocado;
	private Carrinho? _tocado;

	[ObservableProperty]
	private IReadOnlyList<Carrinho> carrinhos = [];

	[ObservableProperty]
	private IReadOnlyList<ItemCarrinho> itens = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(GradeEstrangeira))]
	private IReadOnlyList<GradeTamanho> grade = [];

	/// <summary>O dono dos itens mostrados.</summary>
	[ObservableProperty]
	private Carrinho? carrinhoSelecionado;

	[ObservableProperty]
	private ItemCarrinho? itemSelecionado;

	[ObservableProperty]
	private AcoesCarrinho acoes = AcoesCarrinho.Para(null);

	[ObservableProperty]
	private AcoesItem acoesItem = AcoesItem.Nenhuma;

	[ObservableProperty]
	private bool todosCarrinhosMarcados;

	[ObservableProperty]
	private bool todosItensMarcados;

	public CarrinhoViewModel(SessaoService sessaoService, AtendimentoService atendimentoService, CarrinhoService carrinhoService, CarrinhoTelaService telaService,
		EdicaoItemCarrinhoService edicaoService, FechamentoService fechamentoService, ContatoService contatoService, ClienteService clienteService,
		TransmissaoPedidoService transmissaoService, RelatorioPedidoService relatorioService, EmailPedidoService emailService, IServiceProvider serviceProvider)
	{
		_sessaoService = sessaoService;
		_atendimentoService = atendimentoService;
		_carrinhoService = carrinhoService;
		_telaService = telaService;
		_edicaoService = edicaoService;
		_fechamentoService = fechamentoService;
		_contatoService = contatoService;
		_clienteService = clienteService;
		_transmissaoService = transmissaoService;
		_relatorioService = relatorioService;
		_emailService = emailService;
		_serviceProvider = serviceProvider;
		_sessaoService.AtendimentoAlterado += AoAlterarAtendimento;
	}

	public IndicadorEspera Espera { get; } = new();

	public bool GradeEstrangeira => Grade.Any(g => !string.IsNullOrEmpty(g.DescricaoOriginal));

	private static string T(string chave) => Traducao.Instancia[chave];

	private static Task AtencaoAsync(string chave) => Dialogo.AvisarAsync(T(chave), T("GlobalTituloAtencao"));

	private static Task<bool> PerguntarAsync(string mensagem, string titulo) =>
		Dialogo.PerguntarAsync(mensagem, titulo, T("PegCadClienteBtnSim"), T("PegCadClienteBtnNao"));

	private List<Carrinho> CarrinhosMarcados => Carrinhos.Where(c => c.Marcado).ToList();

	private List<ItemCarrinho> ItensMarcados => Itens.Where(i => i.Marcado).ToList();

	// ------------------------------------------------------------------ Carga

	[RelayCommand]
	private Task AparecerAsync()
	{
		_telaVisivel = true;
		return CarregarAsync();
	}

	public void Desaparecer() => _telaVisivel = false;

	private async void AoAlterarAtendimento()
	{
		// O logoff limpa a sessao: esta tela sai de uso e nao pode continuar presa ao evento.
		if (_sessaoService.UsuarioLogado is null)
		{
			_sessaoService.AtendimentoAlterado -= AoAlterarAtendimento;
			return;
		}

		if (_telaVisivel)
			await CarregarAsync();
	}

	/// <summary>Os marcados continuam marcados. Um pedido que chegue durante a carga e atendido no fim dela.</summary>
	private async Task CarregarAsync()
	{
		if (_carregando)
		{
			_recarregar = true;
			return;
		}

		_carregando = true;
		try
		{
			do
			{
				_recarregar = false;
				await Dialogo.ProtegerAsync(LerCarrinhosAsync);
			}
			while (_recarregar);
		}
		finally
		{
			_carregando = false;
		}
	}

	private async Task LerCarrinhosAsync()
	{
		var marcados = CarrinhosMarcados.Select(c => c.CodCarrinho).ToHashSet();
		List<Carrinho> lidos = _sessaoService is { AtendimentoAtual: { } atendimento, UsuarioLogado: { } usuario }
			? await _telaService.BuscarCarrinhosAsync(atendimento.CodAtendimento, usuario)
			: [];
		foreach (var carrinho in lidos)
			carrinho.Marcado = marcados.Contains(carrinho.CodCarrinho);

		_tocado = null;
		CarrinhoSelecionado = null;
		Carrinhos = lidos;
		TodosCarrinhosMarcados = lidos.Count > 0 && lidos.All(c => c.Marcado);

		// Um carrinho so ja vem escolhido; com varios, os botoes esperam o toque.
		if (lidos.Count == 1)
			Destacar(lidos[0]);
		await MostrarItensAsync(lidos.FirstOrDefault());
		AtualizarAcoes();
	}

	private void Destacar(Carrinho carrinho)
	{
		if (_tocado is { } anterior)
			anterior.Destacado = false;
		_tocado = carrinho;
		carrinho.Destacado = true;
	}

	private async Task MostrarItensAsync(Carrinho? carrinho)
	{
		CarrinhoSelecionado = carrinho;
		_itemTocado = false;
		TodosItensMarcados = false;
		List<ItemCarrinho> lidos = carrinho is null ? [] : await _telaService.BuscarItensAsync(carrinho.CodCarrinho);

		// Outro carrinho foi tocado durante a leitura.
		if (carrinho != CarrinhoSelecionado)
			return;

		Itens = lidos;
		await MostrarGradeAsync(lidos.FirstOrDefault());
		await AtualizarAcoesItemAsync();
	}

	private async Task MostrarGradeAsync(ItemCarrinho? item)
	{
		if (ItemSelecionado is { } anterior)
			anterior.Destacado = false;
		ItemSelecionado = item;
		if (item is null || CarrinhoSelecionado is not { } carrinho)
		{
			Grade = [];
			return;
		}

		item.Destacado = true;
		var lida = await _telaService.BuscarGradeAsync(item, carrinho.CodPessoaCliente);
		if (item == ItemSelecionado)
			Grade = lida;
	}

	// ------------------------------------------------------------------ Toques e marcacao

	[RelayCommand]
	private Task TocarCarrinhoAsync(Carrinho carrinho) => Dialogo.ProtegerAsync(() => EscolherCarrinhoAsync(carrinho));

	private async Task EscolherCarrinhoAsync(Carrinho carrinho)
	{
		Destacar(carrinho);
		AtualizarAcoes();
		if (carrinho != CarrinhoSelecionado)
			await MostrarItensAsync(carrinho);
	}

	[RelayCommand]
	private Task MarcarCarrinhoAsync(Carrinho carrinho) => Dialogo.ProtegerAsync(async () =>
	{
		carrinho.Marcado = !carrinho.Marcado;
		TodosCarrinhosMarcados = Carrinhos.All(c => c.Marcado);
		if (carrinho.Marcado)
			await EscolherCarrinhoAsync(carrinho);
		else
			AtualizarAcoes();
	});

	[RelayCommand]
	private void MarcarTodosCarrinhos()
	{
		if (Carrinhos.Count == 0)
			return;

		TodosCarrinhosMarcados = !TodosCarrinhosMarcados;
		foreach (var carrinho in Carrinhos)
			carrinho.Marcado = TodosCarrinhosMarcados;
		AtualizarAcoes();
	}

	[RelayCommand]
	private Task TocarItemAsync(ItemCarrinho item) => Dialogo.ProtegerAsync(() => EscolherItemAsync(item));

	private async Task EscolherItemAsync(ItemCarrinho item)
	{
		_itemTocado = true;
		await MostrarGradeAsync(item);
		await AtualizarAcoesItemAsync();
	}

	/// <summary>Os itens de um kit sao marcados juntos.</summary>
	[RelayCommand]
	private Task MarcarItemAsync(ItemCarrinho item) => Dialogo.ProtegerAsync(async () =>
	{
		var marcado = !item.Marcado;
		foreach (var igual in item.CodKit is null ? [item] : DoMesmoKit(item))
			igual.Marcado = marcado;
		TodosItensMarcados = Itens.All(i => i.Marcado);

		if (marcado)
			await EscolherItemAsync(item);
		else
			await AtualizarAcoesItemAsync();
	});

	private List<ItemCarrinho> DoMesmoKit(ItemCarrinho item) => Itens.Where(i => i.CodKit == item.CodKit && i.CodDeposito == item.CodDeposito).ToList();

	[RelayCommand]
	private Task MarcarTodosItensAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Itens.Count == 0)
			return;

		TodosItensMarcados = !TodosItensMarcados;
		foreach (var item in Itens)
			item.Marcado = TodosItensMarcados;
		await AtualizarAcoesItemAsync();
	});

	/// <summary>Valem para o carrinho marcado (de preferencia o tocado); sem marcado, para o tocado.</summary>
	private void AtualizarAcoes()
	{
		var marcados = CarrinhosMarcados;
		Acoes = AcoesCarrinho.Para(marcados.Count == 0 ? _tocado : _tocado is { Marcado: true } ? _tocado : marcados[0]);
	}

	private async Task AtualizarAcoesItemAsync()
	{
		var marcados = ItensMarcados;
		if (CarrinhoSelecionado is not { } carrinho || (marcados.Count == 0 && !_itemTocado))
		{
			AcoesItem = AcoesItem.Nenhuma;
			return;
		}

		var prontaEntrega = carrinho.EhProntaEntrega;
		var unico = prontaEntrega || marcados.Count <= 1;
		var acoes = new AcoesItem(unico && carrinho.PermiteAjustePreco, unico, EditarLoja: true, Excluir: true, Editar: !prontaEntrega, Desmembrar: !prontaEntrega);
		AcoesItem = acoes;

		// Na Pronta Entrega so o Estoque Avulso tem a grade editavel.
		var item = marcados.Count switch { 0 => ItemSelecionado, 1 => marcados[0], _ => null };
		if (prontaEntrega && item is not null && await _edicaoService.EhAvulsoAsync(item) && ReferenceEquals(acoes, AcoesItem))
			AcoesItem = acoes with { Editar = true };
	}

	// ------------------------------------------------------------------ Acoes do item

	/// <summary>Null, depois do aviso, se nao houver um item so.</summary>
	private async Task<ItemCarrinho?> ObterItemUnicoAsync()
	{
		var marcados = ItensMarcados;
		if (marcados.Count > 1 && (CarrinhoSelecionado?.EhProntaEntrega != true || !_itemTocado))
		{
			await Dialogo.AvisarAsync(T("CarrinhoMsgMarqueSomenteUmItemEdicao"));
			return null;
		}

		var item = marcados.Count == 1 ? marcados[0] : _itemTocado ? ItemSelecionado : null;
		if (item is null)
			await Dialogo.AvisarAsync(T("CarrinhoMsgMarqueItemEdicao"));
		return item;
	}

	/// <summary>Os marcados ou, sem nenhum, o tocado.</summary>
	private async Task<List<ItemCarrinho>> ObterItensAsync()
	{
		var marcados = ItensMarcados;
		if (marcados.Count == 0 && _itemTocado && ItemSelecionado is { } tocado)
			marcados.Add(tocado);
		if (marcados.Count == 0)
			await Dialogo.AvisarAsync(T("CarrinhoMsgMarqueItemEdicao"));
		return marcados;
	}

	[RelayCommand]
	private Task EditarPrecoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (await ObterItemUnicoAsync() is not { } item || await _edicaoService.BuscarPrecoAsync(item) is not { } precos)
			return;

		var descontos = new DescontosItem(item, await _telaService.BuscarDescontosAsync(item.CodCarrinho));
		await Dialogo.AbrirModalAsync(new EdicaoPrecoPage(new EdicaoPrecoViewModel(_edicaoService, item, precos, descontos, CarregarAsync)));
	});

	[RelayCommand]
	private Task VisualizarDescontoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (await ObterItemUnicoAsync() is { } item)
			await Dialogo.AbrirModalAsync(new DescontoItemPage(new DescontosItem(item, await _telaService.BuscarDescontosAsync(item.CodCarrinho))));
	});

	[RelayCommand]
	private Task EditarLojaAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var itens = await ObterItensAsync();
		if (itens.Count == 0)
			return;

		var atual = itens.All(i => i.NomeLoja == itens[0].NomeLoja) ? itens[0].NomeLoja : null;
		if (await Dialogo.PedirTextoAsync(T("CarrinhoBtnEditarLoja"), atual, T("CarrinhoBtnCancelar")) is not { } loja)
			return;

		await _telaService.EditarLojaAsync(itens, loja);
		await CarregarAsync();
	});

	[RelayCommand]
	private Task EditarItemAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (CarrinhoSelecionado is not { } carrinho)
			return;

		var itens = await ObterItensAsync();
		if (itens.Count > 0 && await EdicaoGradeViewModel.CriarAsync(_edicaoService, _carrinhoService, carrinho, itens, CarregarAsync) is { } edicao)
			await Dialogo.AbrirModalAsync(new EdicaoGradePage(edicao));
	});

	[RelayCommand]
	private Task ExcluirItensAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = ItensMarcados;
		if (CarrinhoSelecionado is not { } carrinho || marcados.Count == 0)
		{
			await Dialogo.AvisarAsync(T("CarrinhoMsgSelecioneItemExcluir"));
			return;
		}

		if (!await PerguntarAsync(T("CarrinhoMsgConfirmaExcluirItens"), T("GlobalTituloAtencao")))
			return;

		// Kit incompleto: sai inteiro, com confirmacao.
		var avisos = string.Empty;
		var esquecidos = new HashSet<ItemCarrinho>();
		foreach (var item in marcados.Where(i => i.CodKit is not null))
		{
			var faltam = DoMesmoKit(item).Where(i => !i.Marcado).ToList();
			if (faltam.Count == 0)
				continue;

			avisos += string.Format(T("CarrinhoMsgKitItemNaoMarcado"), string.Join(",", faltam.Select(i => i.CodProduto)), item.CodKit, item.CodProduto) + "\n";
			esquecidos.UnionWith(faltam);
		}

		if (esquecidos.Count > 0)
		{
			if (!await PerguntarAsync($"{avisos}. {T("CarrinhoMsgConfirmaExclusaoKit")}", "Pegada"))
				return;

			foreach (var item in esquecidos)
				item.Marcado = true;
			marcados.AddRange(esquecidos);
		}

		if (marcados.Count == Itens.Count)
		{
			await Dialogo.AvisarAsync(T("CarrinhoPageVMMessageExcluirTodosItensCarrinho"));
			return;
		}

		try
		{
			await _telaService.ExcluirItensAsync(carrinho.CodCarrinho, marcados.Select(i => i.CodItemCarrinho).ToList());
		}
		catch (Exception ex)
		{
			LogTransmissao.RegistrarErro($"Carrinho {carrinho.CodCarrinho}: excluir itens", ex);
			await Dialogo.AvisarAsync(T("CarrinhoMsgErroExcluirItem"));
			return;
		}

		await Dialogo.AvisarAsync(T("CarrinhoMsgItensExcluidos"));
		await CarregarAsync();
	});

	/// <summary>Os itens marcados vao para um carrinho novo, como no PegadaIOS.</summary>
	[RelayCommand]
	private Task DesmembrarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = ItensMarcados;
		if (CarrinhoSelecionado is not { } carrinho || marcados.Count == 0)
		{
			await AtencaoAsync("CarrinhoMsgItemParaDesmembrar");
			return;
		}

		if (marcados.Count == Itens.Count)
		{
			await AtencaoAsync("CarrinhoMsgNaoPodeDesmembrarTodos");
			return;
		}

		if (_sessaoService is not { AtendimentoAtual: { } atendimento, UsuarioLogado: { } usuario })
			return;

		try
		{
			await _telaService.DesmembrarAsync(carrinho.CodCarrinho, marcados, atendimento.CodAtendimento, usuario);
		}
		catch (Exception ex)
		{
			await Dialogo.AvisarAsync($"{T("CarrinhoPageVMMenssageErroAoDesmembrar")} {ex.Message}");
			return;
		}

		_sessaoService.AvisarCarrinhosAlterados();
		await Dialogo.AvisarAsync(T("CarrinhoPageVMMessageDesmembramentoSucesso"));
		await CarregarAsync();
	});

	// ------------------------------------------------------------------ Acoes do carrinho

	[RelayCommand]
	private Task CopiarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = CarrinhosMarcados;
		if (marcados.Count == 0)
		{
			await Dialogo.AvisarAsync(T("CarrinhoPageVMMessagePrecisaMarcarPedido"));
			return;
		}

		var carrinho = CarrinhoSelecionado is { Marcado: true } exibido ? exibido : marcados[0];
		if (carrinho.EhProntaEntrega)
		{
			await Dialogo.AvisarAsync(T("CarrinhoMsgCopiaSomentePedidoNormal"));
			return;
		}

		await Dialogo.AbrirModalAsync(new CopiaPedidoPage(new CopiaPedidoViewModel(_clienteService, _telaService, _sessaoService, carrinho, async () =>
		{
			_sessaoService.AvisarCarrinhosAlterados();
			await CarregarAsync();
		})));
	});

	[RelayCommand]
	private Task VerCriticaAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var carrinho = _tocado is { Criticado: true } ? _tocado : CarrinhosMarcados.FirstOrDefault(c => c.Criticado);
		if (carrinho is null)
			return;

		var criticas = await _telaService.BuscarCriticasAsync(carrinho.CodCarrinho);
		if (criticas.Count == 0)
			await Dialogo.AvisarAsync(T("PedidoPageVMMessageCriticaNaoBaixada"));
		else
			await Dialogo.AbrirModalAsync(new CriticaCarrinhoPage(carrinho, criticas));
	});

	[RelayCommand]
	private Task FecharAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = CarrinhosMarcados;
		if (marcados.Count == 0)
		{
			await Dialogo.AvisarAsync(T("CarrinhoPageVMMessageSelecionarUmPedidoPEditar"));
			return;
		}

		if (await PodeFecharJuntosAsync(marcados) is { } recusa)
		{
			await Dialogo.AvisarAsync(recusa, T("GlobalTituloAtencao"));
			return;
		}

		var exibido = CarrinhoSelecionado is { Marcado: true } selecionado ? selecionado : marcados[0];
		await Dialogo.AbrirModalAsync(new FechamentoPage(new FechamentoViewModel(
			_fechamentoService, _contatoService, _telaService, _serviceProvider, exibido, marcados, CarregarAsync)));
	});

	/// <summary>Null se os carrinhos podem receber o mesmo fechamento.</summary>
	private async Task<string?> PodeFecharJuntosAsync(List<Carrinho> marcados)
	{
		foreach (var carrinho in marcados)
			if (await _telaService.TemItemSemGradeAsync(carrinho.CodCarrinho))
			{
				var mensagem = $"{T("FechamentoMsgItensSemGrade")} {T("FechamentoMsgPreenchaGrade")}";
				return marcados.Count > 1 ? $"{carrinho.CodCarrinho}: {mensagem}" : mensagem;
			}

		var primeiro = marcados[0];
		if (marcados.Any(c => c.CodTipoPedido != primeiro.CodTipoPedido))
			return T("FechamentoMsgFecharTipoPedido");
		if (string.IsNullOrWhiteSpace(primeiro.Grupo))
			return marcados.Any(c => c.CodPessoaCliente != primeiro.CodPessoaCliente) ? T("FechamentoMsgFecharMesmoCliente") : null;
		return marcados.Any(c => c.Grupo != primeiro.Grupo) ? T("FechamentoMsgFecharMesmoGrupoCliente") : null;
	}

	[RelayCommand]
	private Task TransmitirAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var titulo = T("CarrinhoTituloTransmissao");
		var marcados = CarrinhosMarcados;
		if (marcados.Count == 0)
		{
			await AtencaoAsync("CarrinhoMsgSelecioneCarrinhoTransmissao");
			return;
		}

		if (!await PerguntarAsync(T("CarrinhoMsgConfirmaTransmitir"), titulo))
			return;

		// Nada e enviado se algum dos marcados tiver problema.
		foreach (var carrinho in marcados)
			if (await _transmissaoService.ValidarAsync(carrinho) is { } recusa)
			{
				await Dialogo.AvisarAsync(recusa, titulo);
				return;
			}

		ResultadoTransmissao? resultado = null;
		await Espera.ExecutarAsync(T("CarrinhoPageVMMessageTransmitindoPedido"), async () => resultado = await _transmissaoService.TransmitirAsync(marcados));
		if (resultado is null)
			return;

		if (resultado.Erros.Count > 0)
			await Dialogo.AvisarLongoAsync(Lista("CarrinhoPageVMMessagePedidoComErroTransmissao", resultado.Erros), titulo);
		if (resultado.Criticados.Count > 0)
			await Dialogo.AvisarLongoAsync(Lista("TransmissaoMsgCarrinhoCriticado", resultado.Criticados), titulo);
		if (resultado.Enviados.Count > 0)
		{
			await FecharAtendimentoVazioAsync();
			await Dialogo.AvisarLongoAsync($"{T("CarrinhoMsgPedidosEnviadosSucesso")}\n\n{string.Join("\n", resultado.Enviados)}");
		}

		await CarregarAsync();
		if (resultado.ParaEmail.Count > 0)
			await _emailService.OferecerAsync(resultado.ParaEmail, Espera.ExecutarAsync);

		static string Lista(string chave, List<string> linhas) => $"{T(chave)}\n{string.Join("\n", linhas)}";
	});

	/// <summary>Sem carrinho em digitacao ou criticado, o atendimento termina.</summary>
	private async Task FecharAtendimentoVazioAsync()
	{
		if (_sessaoService.AtendimentoAtual is { } atendimento && await _atendimentoService.FecharAtendimentoAsync(atendimento.CodAtendimento))
			_sessaoService.AtendimentoAtual = null;
		else
			_sessaoService.AvisarCarrinhosAlterados();
	}

	[RelayCommand]
	private Task CancelarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = CarrinhosMarcados;
		if (marcados.Count == 0)
		{
			await AtencaoAsync("CarrinhoMsgSelecioneCarrinhoCancelar");
			return;
		}

		if (!await PerguntarAsync(T("CarrinhoMsgConfirmaCancelar"), T("GlobalTituloAtencao")))
			return;

		var falhas = new List<string>();
		foreach (var carrinho in marcados)
			try
			{
				// O criticado ja existe no servidor: o cancelamento precisa ser enviado.
				if (carrinho.Criticado)
					await Espera.ExecutarAsync($"{T("CarrinhoPageVMMessageTransmitindoPedido")} {carrinho.CodCarrinho}",
						() => _transmissaoService.CancelarCriticadoAsync(carrinho.CodCarrinho));
				else
					await _telaService.AlterarSituacaoAsync(carrinho.CodCarrinho, SituacaoCarrinho.CanceladoLocal, limparCriticas: true);
			}
			catch (Exception ex)
			{
				falhas.Add($"{string.Format(T("CarrinhoMsgNaoFoiPossivelCancelarCarrinho"), carrinho.CodCarrinho)}\n{ex.Message}");
			}

		await FecharAtendimentoVazioAsync();
		if (falhas.Count > 0)
			await Dialogo.AvisarAsync($"{T("CarrinhoPageVMMessageNaoFoiPossivelCancelarPedidos")}. {string.Join("\n", falhas)}");
		if (falhas.Count < marcados.Count)
			await Dialogo.AvisarAsync(T("CarrinhoPageVMMessageCarrinhoCancelado"));
		await CarregarAsync();
	});

	[RelayCommand]
	private Task ImprimirAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = CarrinhosMarcados;
		if (marcados.Count == 0)
			await AtencaoAsync("CarrinhoMsgCarrinhoNaoChecado");
		else
			await Dialogo.AbrirModalAsync(new ImpressaoCarrinhoPage(new ImpressaoCarrinhoViewModel(_relatorioService, _emailService, marcados, Espera.ExecutarAsync)));
	});

	[RelayCommand]
	private Task EnviarEmailAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var marcados = CarrinhosMarcados;
		if (marcados.Count == 0)
			await AtencaoAsync("PedidoTela_CarrinhoTBCell_carrinho_ParaEnvio");
		else if (marcados.Any(c => c.CodPessoaCliente != marcados[0].CodPessoaCliente))
			await AtencaoAsync("PedidoTela_CarrinhoTB_envioEmailMulti");
		else
			await _emailService.AbrirAsync(marcados, Espera.ExecutarAsync);
	});

	[RelayCommand]
	private static Task AvisarSemGradeAsync() => AtencaoAsync("CarrinhoMsgPossuiProdutosSemGrade");
}
