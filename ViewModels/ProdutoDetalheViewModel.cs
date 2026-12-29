using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Detalhe do Produto (CatalogoDetalheTipo1PageViewModel do PegadaMV, ProdutoDetalheAtendimentoViewController do
/// PegadaIOS): fotos, grade, tipo de pedido, semana e inclusao no carrinho. Deslizar a foto troca de cor dentro da
/// lista das Combinacoes.
/// </summary>
public partial class ProdutoDetalheViewModel : BaseViewModel, IAcompanhaAtendimento
{
	private readonly CatalogoService _catalogoService;
	private readonly CarrinhoService _carrinhoService;
	private readonly AtendimentoService _atendimentoService;
	private readonly SessaoService _sessaoService;
	private readonly ConteudoNavegacaoService _navegacaoConteudoService;

	private IReadOnlyList<ModeloCatalogo> _combinacoes = [];
	private Func<Task<IReadOnlyList<ModeloCatalogo>>>? _recarregarCombinacoes;
	private IReadOnlyList<TipoPedido> _tiposPedido = [];
	private IReadOnlyList<SemanaProducao> _semanas = [];
	private string? _modeloCaracteristica;
	private string? _arquivoVideo;
	private bool _incluindo;

	/// <summary>Carga de semanas em andamento: a inclusao espera por ela.</summary>
	private Task _cargaSemanas = Task.CompletedTask;
	private Task _trocaCombinacao = Task.CompletedTask;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ExibeProntaEntrega))]
	private ModeloCatalogo modelo = new();

	/// <summary>O caminhao azul (somente estoque) ocupa o lugar do de pronta entrega.</summary>
	public bool ExibeProntaEntrega => Modelo is { ExibeProntaEntrega: true, IsSoPE: false };

	[ObservableProperty]
	private string titulo = string.Empty;

	[ObservableProperty]
	private string tamanhosCorrugado = string.Empty;

	/// <summary>Null: produto sem foto.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(FontePrincipal))]
	private FotoDetalhe? fotoPrincipal;

	public ImageSource FontePrincipal => FotoPrincipal?.Fonte ?? ImageSource.FromFile("imagem_nao_disponivel.png");

	/// <summary>Miniaturas, com a principal na frente. Vazia quando so ha a principal.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ExibeFotosExtras))]
	private IReadOnlyList<FotoDetalhe> fotosExtras = [];

	public bool ExibeFotosExtras => FotosExtras.Count > 0;

	[ObservableProperty]
	private ImageSource? fotoCaracteristica;

	[ObservableProperty]
	private bool temVideo;

	[ObservableProperty]
	private IReadOnlyList<GradeTamanho> grade = [];

	/// <summary>Quantidade de caixas ("Cx") que multiplica a grade.</summary>
	public GradeTamanho Caixas { get; } = new() { Minimo = 1, Qtd = 1 };

	/// <summary>Produto so de pronta entrega ou fora de linha nao tem grade.</summary>
	[ObservableProperty]
	private bool mostraGrade;

	[ObservableProperty]
	private int totalPares;

	[ObservableProperty]
	private string tituloTipoPedido = string.Empty;

	[ObservableProperty]
	private string tituloSemana = string.Empty;

	[ObservableProperty]
	private PedidoOpcoes? opcoes;

	private TipoPedido? _tipoPedido;
	private SemanaProducao? _semana;

	public ProdutoDetalheViewModel(
		CatalogoService catalogoService,
		CarrinhoService carrinhoService,
		AtendimentoService atendimentoService,
		SessaoService sessaoService,
		ConteudoNavegacaoService navegacaoConteudoService)
	{
		_catalogoService = catalogoService;
		_carrinhoService = carrinhoService;
		_atendimentoService = atendimentoService;
		_sessaoService = sessaoService;
		_navegacaoConteudoService = navegacaoConteudoService;
		Editor = new EditorGrade(_ => AoDigitar());
		Grupo = new PainelGrupoViewModel(carrinhoService);
	}

	public EditorGrade Editor { get; }

	public PainelGrupoViewModel Grupo { get; }

	/// <summary>
	/// combinacoes e a lista que estava na tela, para trocar de cor sem voltar; recarregarCombinacoes a refaz para o
	/// atendimento em uso.
	/// </summary>
	public async Task CarregarAsync(ModeloCatalogo produto, IReadOnlyList<ModeloCatalogo> combinacoes, Func<Task<IReadOnlyList<ModeloCatalogo>>> recarregarCombinacoes)
	{
		_combinacoes = combinacoes;
		_recarregarCombinacoes = recarregarCombinacoes;
		await CarregarProdutoAsync(produto);
		await Grupo.CarregarAsync(_sessaoService.AtendimentoAtual);
	}

	/// <summary>Preco, grade, semanas e grupo dependem do cliente. A inclusao espera pela recarga.</summary>
	public Task AoAlterarAtendimentoAsync()
	{
		var anterior = _trocaCombinacao;
		return _trocaCombinacao = Dialogo.ProtegerAsync(async () =>
		{
			await anterior;
			await RecarregarAsync();
		});
	}

	private async Task RecarregarAsync()
	{
		var (gradeDigitada, caixas, semana) = (Grade, Caixas.Qtd, _semana);

		if (_recarregarCombinacoes is { } recarregar)
			_combinacoes = await recarregar();

		var produto = _combinacoes.FirstOrDefault(c => c.CodProduto == Modelo.CodProduto);
		if (produto is null)
		{
			// Fora da tabela do cliente novo: continua na tela, mas sem o preco do anterior.
			produto = Modelo;
			produto.PrecoPor = null;
			produto.MostraPreco = false;
		}

		await CarregarProdutoAsync(produto);
		await Grupo.CarregarAsync(_sessaoService.AtendimentoAtual);

		CopiarQuantidades(gradeDigitada, Grade);
		Caixas.Qtd = caixas;
		AtualizarTotal();
		if (_semanas.FirstOrDefault(s => s.CodSemana == semana?.CodSemana) is { } mesma)
			DefinirSemana(mesma);
	}

	#region Carga do produto

	private async Task CarregarProdutoAsync(ModeloCatalogo produto)
	{
		var atendimento = _sessaoService.AtendimentoAtual;
		var exibeGrade = !produto.IsSoPE && !produto.ExibeForaLinha;

		// Le tudo antes de mostrar: na troca de cor nao aparece foto de um produto com dados de outro.
		var fotos = await _catalogoService.ObterFotosDetalheAsync(produto.CodProdutoFoto);
		var tamanhos = exibeGrade ? await _carrinhoService.BuscarGradeAsync(produto.CodProduto, atendimento?.CodPessoaCliente) : [];
		var tipos = _sessaoService.UsuarioLogado is { } usuario
			? await _carrinhoService.BuscarTiposPedidoAsync(usuario.CodPessoa, produto.CodLinha)
			: [];

		if (atendimento is not null)
		{
			produto.ItemChecado = await _atendimentoService.EhFavoritoAsync(atendimento.CodAtendimento, produto.CodProduto);
			produto.ItemEstaNoCarrinho = await _carrinhoService.ProdutoEstaNoCarrinhoAsync(atendimento.CodAtendimento, produto.CodProduto);
		}

		Modelo = produto;
		Titulo = CriarTitulo(produto);
		TamanhosCorrugado = $"{Traducao.Instancia["ProdutoDetalheLblTamanhoCorrugado"]} {produto.TamanhoCorrugado}";
		FotoPrincipal = fotos.FirstOrDefault();
		FotosExtras = fotos.Count > 1 ? fotos : [];
		MostraGrade = exibeGrade;

		Editor.Selecionar(null);
		Caixas.Qtd = Caixas.Minimo;
		AplicarUltimaGrade(tamanhos);
		Grade = tamanhos;
		AtualizarTotal();

		_arquivoVideo = string.IsNullOrEmpty(produto.CodLinha) ? null : MarketingService.BuscarArquivo($"{produto.CodLinha}.mp4");
		TemVideo = _arquivoVideo is not null;

		_tiposPedido = tipos;
		DefinirTipoPedido(TipoInicial(tipos));
		await _cargaSemanas;

		_ = CarregarCaracteristicaAsync(produto.CodModelo);
	}

	private string CriarTitulo(ModeloCatalogo produto)
	{
		var descricao = string.IsNullOrEmpty(produto.DescricaoCompleta) ? produto.DescricaoProdutoModelo.ToUpperInvariant() : produto.DescricaoCompleta;
		var posicao = PosicaoNaLista(produto);
		return posicao < 0 ? descricao : $"({posicao + 1}/{_combinacoes.Count}) {descricao}";
	}

	private int PosicaoNaLista(ModeloCatalogo produto) =>
		_combinacoes.ToList().FindIndex(c => c.CodProduto == produto.CodProduto);

	/// <summary>Uma por modelo, no idioma do app: nao muda ao trocar de cor.</summary>
	private async Task CarregarCaracteristicaAsync(string codModelo)
	{
		if (_modeloCaracteristica == codModelo)
			return;

		_modeloCaracteristica = codModelo;
		try
		{
			var diferenciais = await _catalogoService.BuscarDiferenciaisAsync(codModelo, Traducao.Instancia.Idioma);
			FotoCaracteristica = diferenciais.FirstOrDefault()?.Inteira;
		}
		catch (Exception ex)
		{
			// So o quadro da direita fica vazio.
			System.Diagnostics.Debug.WriteLine($"Caracteristica {codModelo}: {ex.Message}");
		}
	}

	#endregion

	#region Troca de cor e zoom

	/// <summary>Deslizar a foto: -1 volta uma cor, 1 avanca. Nas pontas nao faz nada.</summary>
	[RelayCommand]
	private Task TrocarCombinacaoAsync(string passo) => TrocarParaAsync(PosicaoNaLista(Modelo), int.Parse(passo));

	private Task TrocarParaAsync(int atual, int passo)
	{
		var destino = atual + passo;
		if (_incluindo || !_trocaCombinacao.IsCompleted || atual < 0 || destino < 0 || destino >= _combinacoes.Count || passo == 0)
			return Task.CompletedTask;

		return _trocaCombinacao = Dialogo.ProtegerAsync(() => CarregarProdutoAsync(_combinacoes[destino]));
	}

	private int _posicaoZoom;

	[ObservableProperty]
	private bool zoomVisivel;

	[ObservableProperty]
	private string tituloZoom = string.Empty;

	[ObservableProperty]
	private ImageSource? fotoZoom;

	/// <summary>Abre com a foto que esta no detalhe, mesmo que seja uma das extras.</summary>
	[RelayCommand]
	private void AbrirZoom()
	{
		_posicaoZoom = PosicaoNaLista(Modelo);
		TituloZoom = Titulo;
		FotoZoom = FontePrincipal;
		ZoomVisivel = true;
	}

	[RelayCommand]
	private Task TrocarZoomAsync(string passo) => Dialogo.ProtegerAsync(async () =>
	{
		var destino = _posicaoZoom + int.Parse(passo);
		if (_posicaoZoom < 0 || destino < 0 || destino >= _combinacoes.Count)
			return;

		_posicaoZoom = destino;
		var produto = _combinacoes[destino];
		var fotos = await _catalogoService.ObterFotosDetalheAsync(produto.CodProdutoFoto);
		if (destino != _posicaoZoom)
			return;

		TituloZoom = CriarTitulo(produto);
		FotoZoom = fotos.FirstOrDefault()?.Fonte ?? ImageSource.FromFile("imagem_nao_disponivel.png");
	});

	/// <summary>O detalhe passa para a cor que ficou no zoom.</summary>
	[RelayCommand]
	private Task FecharZoomAsync()
	{
		ZoomVisivel = false;
		FotoZoom = null;
		var atual = PosicaoNaLista(Modelo);
		return TrocarParaAsync(atual, _posicaoZoom - atual);
	}

	[RelayCommand]
	private void SelecionarFoto(FotoDetalhe foto) => FotoPrincipal = foto;

	[RelayCommand]
	private Task ExibirCaracteristicaAsync() =>
		FotoCaracteristica is { } foto ? Dialogo.AbrirModalAsync(new ImagemTelaCheiaPage(foto)) : Task.CompletedTask;

	[RelayCommand]
	private async Task ExibirVideoAsync()
	{
		try
		{
			await ReprodutorVideo.AbrirAsync(_arquivoVideo!);
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Video {_arquivoVideo}: {ex.Message}");
			await Dialogo.AvisarAsync(Traducao.Instancia["DetalheMsgErroAbrirVideo"], Traducao.Instancia["DetalheTituloErro"]);
		}
	}

	#endregion

	#region Grade

	/// <summary>Repete a grade do produto anterior quando os tamanhos sao os mesmos.</summary>
	private void AplicarUltimaGrade(IReadOnlyList<GradeTamanho> tamanhos)
	{
		if (_sessaoService.UltimaInclusao.Grade is { } anterior)
			CopiarQuantidades(anterior, tamanhos);
	}

	private static void CopiarQuantidades(IReadOnlyList<GradeTamanho> origem, IReadOnlyList<GradeTamanho> destino)
	{
		if (!origem.Select(g => g.Descricao).SequenceEqual(destino.Select(g => g.Descricao)))
			return;

		for (var i = 0; i < destino.Count; i++)
			destino[i].Qtd = origem[i].Qtd;
	}

	private void AoDigitar()
	{
		AtualizarTotal();

		// So acompanha a digitacao depois da primeira inclusao.
		if (_sessaoService.UltimaInclusao.Grade is not null)
			LembrarGrade();
	}

	private void LembrarGrade() => _sessaoService.UltimaInclusao.Grade = Grade.Select(g => g.Copiar(g.Qtd)).ToList();

	private void AtualizarTotal() => TotalPares = Grade.Sum(g => g.Qtd) * Caixas.Qtd;

	#endregion

	#region Tipo de pedido e semana

	/// <summary>O ultimo usado, o Normal ou o primeiro da lista. Null quando a linha nao tem tipo liberado.</summary>
	private TipoPedido? TipoInicial(IReadOnlyList<TipoPedido> tipos) =>
		tipos.FirstOrDefault(t => t.Descricao == _sessaoService.UltimaInclusao.TipoPedido)
		?? tipos.FirstOrDefault(t => t.CodTipoPedido == TipoPedido.Normal)
		?? tipos.FirstOrDefault();

	private void DefinirTipoPedido(TipoPedido? tipo)
	{
		_tipoPedido = tipo;
		TituloTipoPedido = CriarRotulo("ProdutoDetalheBtnTipoPedido", tipo?.Descricao);
		_cargaSemanas = CarregarSemanasAsync(Modelo, tipo);
	}

	private void DefinirSemana(SemanaProducao? semana)
	{
		_semana = semana;
		TituloSemana = CriarRotulo("ProdutoDetalheBtnSemana", semana?.Descricao);
	}

	private static string CriarRotulo(string chave, string? valor) =>
		string.IsNullOrEmpty(valor) ? Traducao.Instancia[chave] : $"{Traducao.Instancia[chave]}\n{valor}";

	private async Task CarregarSemanasAsync(ModeloCatalogo produto, TipoPedido? tipo)
	{
		var semanas = await _carrinhoService.BuscarSemanasAsync(produto, tipo, _sessaoService.AtendimentoAtual?.CodTabelaPreco);

		// Trocou de tipo ou de produto enquanto carregava: vale a carga mais nova.
		if (!ReferenceEquals(tipo, _tipoPedido) || !ReferenceEquals(produto, Modelo))
			return;

		_semanas = semanas;
		DefinirSemana(semanas.FirstOrDefault(s => s.CodSemana == _sessaoService.UltimaInclusao.CodSemana) ?? semanas.FirstOrDefault());
	}

	[RelayCommand]
	private void EscolherTipoPedido(View campo)
	{
		if (_incluindo || _tiposPedido.Count == 0)
			return;

		Opcoes = new PedidoOpcoes(
			_tiposPedido.Select(t => new OpcaoFiltro { Codigo = t.CodTipoPedido, Descricao = t.Descricao }).ToList(),
			opcao => _ = Dialogo.ProtegerAsync(async () =>
			{
				var tipo = _tiposPedido.First(t => t.CodTipoPedido == opcao.Codigo);
				_sessaoService.UltimaInclusao.TipoPedido = tipo.Descricao;
				DefinirTipoPedido(tipo);
				await _cargaSemanas;
			}),
			campo);
	}

	[RelayCommand]
	private void EscolherSemana(View campo)
	{
		if (_incluindo || _semanas.Count == 0)
			return;

		Opcoes = new PedidoOpcoes(
			_semanas.Select(s => new OpcaoFiltro { Codigo = s.CodSemana, Descricao = s.Descricao }).ToList(),
			opcao => DefinirSemana(_semanas.First(s => s.CodSemana == opcao.Codigo)),
			campo);
	}

	#endregion

	#region Inclusao

	[RelayCommand]
	private async Task IncluirAsync()
	{
		if (_incluindo)
			return;

		_incluindo = true;
		try
		{
			await Dialogo.ProtegerAsync(ValidarEIncluirAsync);
		}
		finally
		{
			_incluindo = false;
		}
	}

	private async Task ValidarEIncluirAsync()
	{
		// Tocado durante a troca de cor ou de tipo: espera para nao misturar dados.
		await _trocaCombinacao;
		await _cargaSemanas;

		var traducao = Traducao.Instancia;
		if (_sessaoService.AtendimentoAtual is not { } atendimento)
		{
			await Dialogo.AvisarAsync(traducao["CatalogoMsgSemAtendimentoInclusao"], traducao["DetalheTituloAtendimento"]);
			return;
		}

		if (await _carrinhoService.PrecoVencidoAsync(atendimento.CodTabelaPreco, Modelo.CodProduto))
		{
			await Dialogo.AvisarAsync(traducao["DetalheMsgSemanaProducaoIndisponivel"], traducao["GlobalTituloAtencao"]);
			return;
		}

		if (Modelo.PrecoPor is null or <= 0)
		{
			await Dialogo.AvisarAsync($"{traducao["DetalheMsgPrecoInvalidoDesc"]} {Modelo.Descricao}!", traducao["DetalheTituloPrecoInvalido"]);
			return;
		}

		if (_tipoPedido is not { } tipo)
		{
			await Dialogo.AvisarAsync(traducao["ProdutoDetalheMsgTipoPedidoNaoSelecionado"]);
			return;
		}

		if (_semana is not { } semana)
		{
			await Dialogo.AvisarAsync(traducao["DetalheMsgSemanaNaoSelecionada"]);
			return;
		}

		if (Grade.Count == 0)
			return;

		var contexto = new ContextoInclusao(Modelo, tipo, semana, Grade[0].CodGrade);
		var digitada = Grade.Select(g => g.Copiar(g.Qtd)).ToList();
		var pares = digitada.Sum(g => g.Qtd);

		// Sem quantidade o item entra sem grade, para ser informada depois no carrinho.
		if (pares > 0 && await _carrinhoService.ExigeCorrugadoAsync(tipo.CodTipoPedido))
		{
			var corrugados = await _carrinhoService.BuscarCorrugadosAsync(Modelo.CodModelo);
			if (!corrugados.Contains(pares))
			{
				await Dialogo.AbrirModalAsync(new EncaixotamentoPage(new EncaixotamentoViewModel(
					digitada, corrugados, caixas => IncluirCaixasAsync(atendimento, contexto, caixas))));
				return;
			}
		}

		await GravarAsync(atendimento, contexto, [new ItemInclusao(Math.Max(1, Caixas.Qtd), digitada)]);
	}

	private async Task IncluirCaixasAsync(Atendimento atendimento, ContextoInclusao contexto, IReadOnlyList<ItemInclusao> caixas)
	{
		if (_incluindo)
			return;

		_incluindo = true;
		try
		{
			await Dialogo.ProtegerAsync(() => GravarAsync(atendimento, contexto, caixas));
		}
		finally
		{
			_incluindo = false;
		}
	}

	/// <summary>No atendimento de grupo, cada cliente marcado recebe os mesmos itens no seu carrinho.</summary>
	private async Task GravarAsync(Atendimento atendimento, ContextoInclusao contexto, IReadOnlyList<ItemInclusao> itens)
	{
		var traducao = Traducao.Instancia;
		var clientes = atendimento.EhGrupo
			? Grupo.Selecionados.Select(c => (c.CodPessoaCliente, Nome: c.RazaoSocial)).ToList()
			: [(atendimento.CodPessoaCliente ?? string.Empty, null)];
		if (clientes.Count == 0)
		{
			await Dialogo.AvisarAsync(traducao["DetalheMsgSelecioneClienteInclusao"], traducao["DetalheTituloAtendimento"]);
			return;
		}

		var carrinhos = new List<string>();
		var mensagens = new List<string>();
		foreach (var (codPessoaCliente, nome) in clientes)
		{
			try
			{
				carrinhos.Add(await _carrinhoService.IncluirAsync(atendimento, codPessoaCliente, _sessaoService.UsuarioLogado!, contexto, itens));
			}
			catch (Exception ex)
			{
				mensagens.Add($"{traducao["DetalheMsgProblemaInclusao"]} {(nome is null ? string.Empty : $"{nome}: ")}{ex.Message}");
			}
		}

		if (carrinhos.Count > 0)
		{
			mensagens.Insert(0, carrinhos.Count == 1
				? $"{traducao["DetalheMsgItemIncluido"]} {carrinhos[0]}"
				: $"{traducao["DetalheMsgItensIncluidosGrupo"]} {carrinhos.Count} {traducao["DetalheMsgItensIncluidosGrupoCompl"]} {string.Join(", ", carrinhos)}");

			contexto.Produto.ItemEstaNoCarrinho = true;
			_sessaoService.UltimaInclusao.CodSemana = contexto.Semana.CodSemana;
			LembrarGrade();
			_sessaoService.AvisarCarrinhosAlterados();
		}

		await Dialogo.AvisarAsync(string.Join("\n", mensagens), traducao["DetalheTituloAtendimento"]);
	}

	#endregion

	[RelayCommand]
	private void Voltar() => _navegacaoConteudoService.Voltar();

	/// <summary>Estrela: favorito do atendimento.</summary>
	[RelayCommand]
	private Task AlternarFavoritoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (_sessaoService.AtendimentoAtual is not { } atendimento)
		{
			await Dialogo.AvisarAsync(Traducao.Instancia["CatalogoMsgSemAtendimentoInclusao"], Traducao.Instancia["GlobalTituloAtencao"]);
			return;
		}

		Modelo.ItemChecado = await _atendimentoService.AlternarFavoritoAsync(atendimento.CodAtendimento, Modelo.CodProduto);
	});
}
