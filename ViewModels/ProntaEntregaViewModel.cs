using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Services.Pdf;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Pronta Entrega - porte do ProntaEntregaPageViewModel do PegadaMV: filtros, lista por produto/CD/disponibilidade e,
/// embaixo, foto, precos e grade da linha selecionada, vendida por caixa ou, no estoque avulso, por par.
/// </summary>
public partial class ProntaEntregaViewModel : BaseViewModel
{
	private const string TipoProntaEntrega = "7";
	private const int NiveisNaBarra = 3;
	private const int LadoFotoAmpliada = 1600;
	private static readonly TimeSpan DuracaoAviso = TimeSpan.FromSeconds(3);
	private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

	private readonly ProntaEntregaService _prontaEntregaService;
	private readonly NivelService _nivelService;
	private readonly CatalogoService _catalogoService;
	private readonly TabelaPrecoService _tabelaPrecoService;
	private readonly AtendimentoService _atendimentoService;
	private readonly CarrinhoService _carrinhoService;
	private readonly SessaoService _sessaoService;
	private readonly RelatorioProntaEntregaService _relatorioService;

	private Task? _configuracao;
	private ConsultaProntaEntrega? _ultimaConsulta;
	private int _sequenciaConsulta;
	private int _sequenciaAviso;
	private bool _telaVisivel;
	private bool _consultaPendente;
	private bool _incluindo;
	private OrdemPE _ordem;

	/// <summary>Linha a que a Grade pertence: entre um toque e a leitura do banco ela ainda e da linha anterior.</summary>
	private ModeloProntaEntrega? _donoDaGrade;
	private IReadOnlyList<TipoPedido> _tiposPedido = [];
	private TipoPedido? _tipoPedido;

	public ProntaEntregaViewModel(
		ProntaEntregaService prontaEntregaService,
		NivelService nivelService,
		CatalogoService catalogoService,
		TabelaPrecoService tabelaPrecoService,
		AtendimentoService atendimentoService,
		CarrinhoService carrinhoService,
		SessaoService sessaoService,
		RelatorioProntaEntregaService relatorioService)
	{
		_prontaEntregaService = prontaEntregaService;
		_nivelService = nivelService;
		_catalogoService = catalogoService;
		_tabelaPrecoService = tabelaPrecoService;
		_atendimentoService = atendimentoService;
		_carrinhoService = carrinhoService;
		_sessaoService = sessaoService;
		_relatorioService = relatorioService;

		Niveis = new FiltroNiveis(
			(codNivel, anteriores) => _nivelService.GetNivelProntaEntregaAsync(codNivel, anteriores, _sessaoService.UsuarioLogado?.CodPessoaCD ?? string.Empty),
			ConsultarTelaAsync);
		Editor = new EditorGrade(_ => OnPropertyChanged(nameof(TotalSolicitadoAvulso))) { SomaComTeclado = true, AoPassarMaximo = AvisarLimite };
		OpcoesFiltro = [Promocional, Favoritos, CampeaoVenda, Recomendacao, EstoqueFuturo, EstoqueCaixa, EstoqueAvulso, Midia, MidiaAuxiliar, Novidade];

		_sessaoService.AtendimentoAlterado += AoAlterarAtendimento;
		_atendimentoService.FavoritosLimpos += AoLimparFavoritos;
	}

	private Atendimento? Atendimento => _sessaoService.AtendimentoAtual;

	private static string Texto(string chave) => Traducao.Instancia[chave];

	// ------------------------------------------------------------------ Entrada e saida da tela

	/// <summary>A tela guarda filtros e lista entre uma visita e outra; so refaz a consulta que ficou velha.</summary>
	[RelayCommand]
	private Task AparecerAsync() => Dialogo.ProtegerAsync(async () =>
	{
		_telaVisivel = true;
		await ConfigurarAsync();

		if (_ultimaConsulta is not { } ultima)
			return;

		if (_consultaPendente || ultima.Favoritos || ultima.CodTabelaPreco != Atendimento?.CodTabelaPreco)
		{
			await AtualizarDescricaoTabelaAsync();
			await ConsultarAsync(ultima);
		}
	});

	public void Desaparecer() => _telaVisivel = false;

	private Task ConfigurarAsync()
	{
		if (_configuracao is null || _configuracao.IsFaulted)
			_configuracao = CarregarConfiguracaoAsync();
		return _configuracao;
	}

	private async Task CarregarConfiguracaoAsync()
	{
		Niveis.Configurar(await _nivelService.GetConfiguracaoProntaEntregaAsync(_sessaoService.UsuarioLogado?.CodMarca));
		await AtualizarDescricaoTabelaAsync();
	}

	/// <summary>Icones de estoque do Catalogo: descarta os filtros anteriores e consulta so o produto.</summary>
	public Task ConsultarProdutoAsync(PedidoProntaEntrega pedido) => Dialogo.ProtegerAsync(async () =>
	{
		_ultimaConsulta = null;
		await ConfigurarAsync();

		LimparFiltros();
		_ordem = OrdemPE.Padrao;
		AtualizarSetas();
		FiltroPesquisa = pedido.Codigo;
		EstoqueCaixa.Marcado = pedido.Estoque == TipoEstoquePE.Disponivel;
		EstoqueFuturo.Marcado = pedido.Estoque == TipoEstoquePE.Futuro;
		EstoqueAvulso.Marcado = pedido.Estoque == TipoEstoquePE.Avulso;
		await ConsultarTelaAsync();
	});

	/// <summary>Outro cliente, outra tabela: os precos da lista deixam de valer, entao ela e consultada de novo.</summary>
	private async void AoAlterarAtendimento()
	{
		// O logoff limpa a sessao: esta tela sai de uso e nao pode continuar presa ao evento.
		if (_sessaoService.UsuarioLogado is null)
		{
			_sessaoService.AtendimentoAlterado -= AoAlterarAtendimento;
			_atendimentoService.FavoritosLimpos -= AoLimparFavoritos;
			return;
		}

		if (!Niveis.Configurado)
			return;

		await Dialogo.ProtegerAsync(async () =>
		{
			PopupTabelaAberto = false;
			await AtualizarDescricaoTabelaAsync();
			if (_ultimaConsulta is not { } ultima)
				return;

			if (_telaVisivel)
				await ConsultarAsync(ultima);
			else
				_consultaPendente = true;
		});
	}

	private void AoLimparFavoritos(string codAtendimento)
	{
		if (codAtendimento != Atendimento?.CodAtendimento)
			return;

		foreach (var modelo in Modelos)
			modelo.Favorito = false;
	}

	// ------------------------------------------------------------------ Filtros

	public FiltroNiveis Niveis { get; }

	public OpcaoCatalogo Promocional { get; } = new("CatalogoFiltroPromocional");
	public OpcaoCatalogo Favoritos { get; } = new("CatalogoFiltroFavoritos");
	public OpcaoCatalogo CampeaoVenda { get; } = new("CatalogoFiltroCampeaoVenda");
	public OpcaoCatalogo Recomendacao { get; } = new("CatalogoFiltroRecomendacao");
	public OpcaoCatalogo EstoqueFuturo { get; } = new("CatalogoFiltroEstFuturo");
	public OpcaoCatalogo EstoqueCaixa { get; } = new("CatalogoFiltroEstCaixa");
	public OpcaoCatalogo EstoqueAvulso { get; } = new("CatalogoFiltroEstAvulso");
	public OpcaoCatalogo Midia { get; } = new("CatalogoFiltroMidia");
	public OpcaoCatalogo MidiaAuxiliar { get; } = new("CatalogoFiltroMidiaAux");
	public OpcaoCatalogo Novidade { get; } = new("CatalogoFiltroNovidade");

	/// <summary>Checks do painel, na ordem do PegadaIOS.</summary>
	public IReadOnlyList<OpcaoCatalogo> OpcoesFiltro { get; }

	[ObservableProperty] private bool isMaisFiltrosAberto;
	[ObservableProperty] private string filtroPesquisa = string.Empty;

	/// <summary>Icone ao lado de +Filtros: a ultima consulta usou algo do painel.</summary>
	[ObservableProperty] private bool filtroAtivo;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(InicioTexto))]
	private DateTime? inicioPeriodo;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(FimTexto))]
	private DateTime? fimPeriodo;

	public string InicioTexto => FormatarData(InicioPeriodo);

	public string FimTexto => FormatarData(FimPeriodo);

	private static string FormatarData(DateTime? data) => data?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty;

	[ObservableProperty] private bool calendarioAberto;
	[ObservableProperty] private DateTime? dataCalendario;
	private bool _escolhendoInicio;

	[RelayCommand]
	private void AbrirCalendario(string campo)
	{
		_escolhendoInicio = campo == "Inicio";
		DataCalendario = _escolhendoInicio ? InicioPeriodo : FimPeriodo;
		CalendarioAberto = true;
	}

	[RelayCommand]
	private void EscolherData(DateTime data)
	{
		CalendarioAberto = false;
		if (_escolhendoInicio)
			InicioPeriodo = data;
		else
			FimPeriodo = data;
	}

	[RelayCommand]
	private void FecharCalendario() => CalendarioAberto = false;

	[RelayCommand]
	private void AbrirMaisFiltros() => IsMaisFiltrosAberto = true;

	[RelayCommand]
	private static void AlternarOpcao(OpcaoCatalogo opcao) => opcao.Marcado = !opcao.Marcado;

	[RelayCommand]
	private void LimparPesquisa() => FiltroPesquisa = string.Empty;

	/// <summary>Zera pesquisa, checks, periodo e todos os niveis; quem consulta e o OK.</summary>
	[RelayCommand]
	private void LimparFiltros()
	{
		FiltroPesquisa = string.Empty;
		foreach (var opcao in OpcoesFiltro)
			opcao.Marcado = false;

		InicioPeriodo = FimPeriodo = null;
		Niveis.Limpar();
	}

	// ------------------------------------------------------------------ Tabela de preco e cifrao

	[ObservableProperty] private bool popupTabelaAberto;
	[ObservableProperty] private IReadOnlyList<TabelaPreco> tabelasPreco = [];
	[ObservableProperty] private string? tabelaPrecoSelecionada;

	[ObservableProperty] private bool exibirPreco = true;

	private async Task AtualizarDescricaoTabelaAsync()
	{
		var atendimento = Atendimento;
		var tabela = await _tabelaPrecoService.BuscarTabelaPorCodigoAsync(atendimento?.CodTabelaPreco);
		if (atendimento == Atendimento)
			TabelaPrecoSelecionada = tabela?.Descricao;
	}

	[RelayCommand]
	private Task AbrirTabelaPrecoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Atendimento is not { CodPessoaCliente.Length: > 0 } atendimento)
		{
			await Dialogo.AvisarAsync(Texto("CatalogoMsgSelecioneClienteTabelaPreco"));
			return;
		}

		TabelasPreco = await _tabelaPrecoService.BuscarTabelasDoClienteAsync(atendimento.CodPessoaCliente);
		PopupTabelaAberto = TabelasPreco.Count > 0;
	});

	[RelayCommand]
	private void FecharTabelaPreco() => PopupTabelaAberto = false;

	/// <summary>A tabela escolhida fica gravada no atendimento, para as outras telas e a proxima abertura do app.</summary>
	[RelayCommand]
	private Task SelecionarTabelaPrecoAsync(TabelaPreco tabela) => Dialogo.ProtegerAsync(async () =>
	{
		PopupTabelaAberto = false;
		if (Atendimento is not { } atendimento)
			return;

		await _atendimentoService.AtualizarTabelaPrecoAsync(atendimento.CodAtendimento, tabela.CodTabelaPreco);
		atendimento.CodTabelaPreco = tabela.CodTabelaPreco;
		TabelaPrecoSelecionada = tabela.Descricao;
		await ConsultarTelaAsync();
	});

	[RelayCommand]
	private async Task AlternarExibirPrecoAsync()
	{
		if (Atendimento is null)
		{
			ExibirPreco = false;
			AtualizarPrecos();
			await Dialogo.AvisarAsync(Texto("CatalogoMsgAtendimentoParaPrecos"));
			return;
		}

		ExibirPreco = !ExibirPreco;
		AtualizarPrecos();
	}

	// ------------------------------------------------------------------ Consulta

	[ObservableProperty] private IReadOnlyList<ModeloProntaEntrega> modelos = [];

	[ObservableProperty] private bool ordenaProduto;
	[ObservableProperty] private bool ordenaPares;
	[ObservableProperty] private string setaOrdem = "icon_down.png";

	/// <summary>Consultar, OK do painel e Enter na pesquisa.</summary>
	[RelayCommand]
	private Task PesquisarAsync() => Dialogo.ProtegerAsync(ConsultarTelaAsync);

	/// <summary>Toque no titulo Produto: crescente, decrescente e volta a ordem padrao.</summary>
	[RelayCommand]
	private Task OrdenarProdutoAsync() => OrdenarAsync(OrdemPE.ProdutoCrescente, OrdemPE.ProdutoDecrescente);

	[RelayCommand]
	private Task OrdenarParesAsync() => OrdenarAsync(OrdemPE.ParesCrescente, OrdemPE.ParesDecrescente);

	private Task OrdenarAsync(OrdemPE crescente, OrdemPE decrescente)
	{
		_ordem = _ordem == crescente ? decrescente : _ordem == decrescente ? OrdemPE.Padrao : crescente;
		AtualizarSetas();
		return Dialogo.ProtegerAsync(ConsultarTelaAsync);
	}

	private void AtualizarSetas()
	{
		OrdenaProduto = _ordem is OrdemPE.ProdutoCrescente or OrdemPE.ProdutoDecrescente;
		OrdenaPares = _ordem is OrdemPE.ParesCrescente or OrdemPE.ParesDecrescente;
		SetaOrdem = _ordem is OrdemPE.ProdutoDecrescente or OrdemPE.ParesDecrescente ? "icon_up.png" : "icon_down.png";
	}

	private Task ConsultarTelaAsync()
	{
		IsMaisFiltrosAberto = false;
		FiltroAtivo = !string.IsNullOrWhiteSpace(FiltroPesquisa)
			|| OpcoesFiltro.Any(o => o.Marcado)
			|| InicioPeriodo is not null || FimPeriodo is not null
			|| Niveis.TemSelecao(aPartirDe: NiveisNaBarra);

		return ConsultarAsync(new ConsultaProntaEntrega
		{
			Filtros = Niveis.Selecionados,
			Pesquisa = FiltroPesquisa,
			Promocional = Promocional.Marcado,
			Favoritos = Favoritos.Marcado,
			CampeaoVenda = CampeaoVenda.Marcado,
			Recomendacao = Recomendacao.Marcado,
			EstoqueFuturo = EstoqueFuturo.Marcado,
			EstoqueCaixa = EstoqueCaixa.Marcado,
			EstoqueAvulso = EstoqueAvulso.Marcado,
			Midia = Midia.Marcado,
			MidiaAuxiliar = MidiaAuxiliar.Marcado,
			Novidade = Novidade.Marcado,
			InicioEstoqueFuturo = InicioPeriodo,
			FimEstoqueFuturo = FimPeriodo,
			Ordem = _ordem,
		});
	}

	/// <summary>Atendimento e tabela sao sempre os do momento, mesmo ao repetir a ultima consulta.</summary>
	private async Task ConsultarAsync(ConsultaProntaEntrega consulta)
	{
		consulta.CodAtendimento = Atendimento?.CodAtendimento;
		consulta.CodTabelaPreco = Atendimento?.CodTabelaPreco;
		_ultimaConsulta = consulta;
		_consultaPendente = false;

		// So a consulta mais recente vale: uma antiga que termine depois traria a lista do filtro anterior.
		var sequencia = ++_sequenciaConsulta;
		List<ModeloProntaEntrega> resultado;
		IsBusy = true;
		try
		{
			resultado = await _prontaEntregaService.BuscarAsync(consulta);
		}
		finally
		{
			if (sequencia == _sequenciaConsulta)
				IsBusy = false;
		}

		if (sequencia != _sequenciaConsulta)
			return;

		Modelos = resultado;
		AtualizarTotalPares();

		if (resultado.Count == 0)
		{
			LimparSelecao();
			await Dialogo.AvisarAsync("Não foi encontrado modelos para os filtros informados");
			return;
		}

		await SelecionarModeloAsync(resultado[0]);
	}

	// ------------------------------------------------------------------ Imprimir

	[ObservableProperty] private bool imprimindo;

	/// <summary>Gera o relatorio com a lista da tela, nos filtros da consulta que a trouxe, e abre o PDF.</summary>
	[RelayCommand]
	private Task ImprimirAsync() => Dialogo.ProtegerAsync(async () =>
	{
		string arquivo;
		Imprimindo = true;
		try
		{
			arquivo = await _relatorioService.GerarAsync(new PedidoRelatorioPE(
				Modelos,
				_ultimaConsulta,
				Segmento: Descrever(0),
				Fabrica: Descrever(1),
				Linha: Descrever(2),
				ExibirPreco,
				Atendimento?.CodPessoaCliente));
		}
		finally
		{
			Imprimindo = false;
		}

		await VisualizadorPdf.AbrirAsync(arquivo);

		string Descrever(int nivel) => Niveis.Descrever(nivel, _ultimaConsulta?.Filtros ?? []);
	});

	// ------------------------------------------------------------------ Linha selecionada

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(ExibeFavorito), nameof(ExibeAvulso), nameof(ExibeFuturo), nameof(ExibeDesconto), nameof(DescontoTexto))]
	private ModeloProntaEntrega? modelo;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TotalSolicitadoAvulso))]
	private GradeProntaEntrega? grade;

	[ObservableProperty] private string totalCaixa = Texto("ProntaEntregaTotalEstoqueCaixa");
	[ObservableProperty] private string totalFuturo = Texto("ProntaEntregaTotalEstoqueFuturo");
	[ObservableProperty] private string totalAvulso = Texto("ProntaEntregaTotalEstoqueAvulso");
	[ObservableProperty] private string totalPares = Texto("ProntaEntregaTotalPares");

	public EditorGrade Editor { get; }

	public int TotalSolicitadoAvulso => Grade?.Avulso.Sum(t => t.Qtd) ?? 0;

	/// <summary>A estrela pertence ao atendimento da lista; ao troca-lo ela so volta com a consulta nova.</summary>
	public bool ExibeFavorito => Modelo is not null && Atendimento is { } atual && _ultimaConsulta?.CodAtendimento == atual.CodAtendimento;

	public bool ExibeAvulso => Modelo is { } m && (m.ExibeEstoqueAvulso || m.EhAvulso);

	public bool ExibeFuturo => Modelo?.IndEstoqueFuturo == true;

	public bool ExibeDesconto => Modelo?.Desconto > 0;

	public string DescontoTexto => $"-{(Modelo?.Desconto ?? 0).ToString("0.##", CultureInfo.InvariantCulture)}%";

	/// <summary>
	/// Toques rapidos em varias linhas rodam em paralelo: o que voltar depois de outra linha ja ter sido tocada e
	/// descartado.
	/// </summary>
	[RelayCommand(AllowConcurrentExecutions = true)]
	private Task SelecionarModeloAsync(ModeloProntaEntrega escolhido) => Dialogo.ProtegerAsync(async () =>
	{
		if (Modelo is { } anterior)
			anterior.Selecionado = false;

		escolhido.Selecionado = true;
		Modelo = escolhido;
		Editor.Selecionar(null);
		AtualizarPrecos();

		await AtualizarGradeAsync(escolhido);
		await AtualizarResumoAsync(escolhido);

		var tipos = await _prontaEntregaService.BuscarTiposPedidoAsync(escolhido.CodLinha);
		if (escolhido != Modelo)
			return;

		_tiposPedido = tipos;
		DefinirTipoPedido(TipoInicial());
	});

	private void LimparSelecao()
	{
		Modelo = null;
		_donoDaGrade = null;
		Grade = null;
		Editor.Selecionar(null);
		Editor.TecladoVisivel = false;
		AtualizarPrecos();
		ExibirResumo(null);
	}

	private async Task AtualizarGradeAsync(ModeloProntaEntrega dono)
	{
		var nova = await _prontaEntregaService.BuscarGradeAsync(dono, Atendimento?.CodPessoaCliente);
		if (dono != Modelo)
			return;

		_donoDaGrade = dono;
		Editor.Selecionar(null);
		Grade = nova;
	}

	private async Task AtualizarResumoAsync(ModeloProntaEntrega dono)
	{
		var resumo = await _prontaEntregaService.BuscarResumoAsync(dono);
		if (dono == Modelo)
			ExibirResumo(resumo);
	}

	private void ExibirResumo(ResumoProntaEntrega? resumo)
	{
		TotalCaixa = Montar("ProntaEntregaTotalEstoqueCaixa", resumo?.Caixa);
		TotalFuturo = Montar("ProntaEntregaTotalEstoqueFuturo", resumo?.Futuro);
		TotalAvulso = Montar("ProntaEntregaTotalEstoqueAvulso", resumo?.Avulso);

		static string Montar(string chave, decimal? pares) => $"{Texto(chave)}{pares?.ToString("0.#####", CultureInfo.InvariantCulture)} ";
	}

	private void AtualizarTotalPares() => TotalPares = $"{Texto("ProntaEntregaTotalPares")}{Modelos.Sum(m => m.Pares)}  ";

	[RelayCommand]
	private Task AlternarFavoritoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Modelo is not { } atual || Atendimento is not { } atendimento)
			return;

		var favorito = await _atendimentoService.AlternarFavoritoAsync(atendimento.CodAtendimento, atual.CodProduto);

		// O mesmo produto aparece uma vez por CD e disponibilidade.
		foreach (var linha in Modelos.Where(m => m.CodProduto == atual.CodProduto))
			linha.Favorito = favorito;
	});

	// ------------------------------------------------------------------ Precos sobre a foto

	[ObservableProperty] private bool exibePrecoDe;
	[ObservableProperty] private string precoDe = string.Empty;
	[ObservableProperty] private bool exibePrecoPor;
	[ObservableProperty] private string precoPor = string.Empty;
	[ObservableProperty] private Color corPreco = Colors.Black;
	[ObservableProperty] private FontAttributes atributosPreco;
	[ObservableProperty] private double tamanhoPreco = 16;
	[ObservableProperty] private bool exibePvl;
	[ObservableProperty] private string pvl = string.Empty;

	/// <summary>setItemSelecionado do PegadaIOS: De/Por na promocao, preco simples fora dela, ja com o desconto abatido.</summary>
	private void AtualizarPrecos()
	{
		var m = Modelo;
		var mostra = m is not null && ExibirPreco && Atendimento is not null;
		var preco = m?.PrecoVenda ?? 0;
		var original = m?.PrecoOriginal ?? 0;
		var desconto = m?.Desconto ?? 0;
		var promocao = m?.ItemEPromocao == true;

		decimal Abater(decimal valor) => valor - valor * desconto / 100;

		var valor = desconto <= 0 ? preco : promocao && preco <= 0 ? Abater(original) : Abater(preco);
		var rotulo = promocao || desconto > 0 ? Texto("ProntaEntregaPrecoPor") : string.Empty;

		ExibePrecoDe = mostra && promocao && original > 0;
		PrecoDe = $"{Texto("ProntaEntregaPrecoDe")}{m?.Moeda}:{Formatar(original)}";
		ExibePrecoPor = mostra && (promocao || preco > 0);
		PrecoPor = $"{rotulo}{m?.Moeda}:{Formatar(valor)}";
		CorPreco = promocao ? Color.FromArgb("#006633") : Colors.Black;
		AtributosPreco = promocao ? FontAttributes.Bold : FontAttributes.None;
		TamanhoPreco = promocao ? 17 : desconto > 0 ? 16 : 14;
		ExibePvl = mostra;
		Pvl = $"{Texto("PdfColPvl")}:{Formatar(m?.PrecoPVL ?? 0)}";

		static string Formatar(decimal v) => v.ToString("#,##0.00", PtBr);
	}

	// ------------------------------------------------------------------ Foto ampliada

	[ObservableProperty] private bool fotoAmpliadaAberta;
	[ObservableProperty] private ImageSource? fotoAmpliada;

	[RelayCommand]
	private Task AmpliarFotoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Modelo is not { } atual)
			return;

		var imagem = await _catalogoService.ObterImagemAsync(atual.CodProdutoFoto ?? string.Empty, LadoFotoAmpliada);
		if (atual != Modelo)
			return;

		FotoAmpliada = imagem ?? "imagem_nao_disponivel.png";
		FotoAmpliadaAberta = true;
	});

	[RelayCommand]
	private void FecharFoto()
	{
		FotoAmpliadaAberta = false;
		FotoAmpliada = null;
	}

	// ------------------------------------------------------------------ Tipo de pedido

	[ObservableProperty] private string tituloTipoPedido = string.Empty;
	[ObservableProperty] private PedidoOpcoes? selecaoOpcoes;
	[ObservableProperty] private string nomeLoja = string.Empty;

	/// <summary>
	/// O ultimo usado, pela descricao (o codigo muda de uma linha para outra); depois o "Pedido Pronta Entrega"; por fim
	/// o primeiro liberado.
	/// </summary>
	private TipoPedido? TipoInicial() =>
		_tiposPedido.FirstOrDefault(t => t.Descricao == _sessaoService.UltimaInclusao.TipoPedidoProntaEntrega)
		?? _tiposPedido.FirstOrDefault(t => t.CodTipoPedido == TipoProntaEntrega)
		?? _tiposPedido.FirstOrDefault();

	private void DefinirTipoPedido(TipoPedido? tipo)
	{
		_tipoPedido = tipo;
		TituloTipoPedido = $"{Texto("ProdutoDetalheBtnTipoPedido")}\n{tipo?.Descricao}";
	}

	[RelayCommand]
	private void EscolherTipoPedido(View campo)
	{
		if (_tiposPedido.Count == 0)
			return;

		SelecaoOpcoes = new PedidoOpcoes(
			_tiposPedido.Select(t => new OpcaoFiltro { Codigo = t.CodTipoPedido, Descricao = t.Descricao }).ToList(),
			opcao =>
			{
				var tipo = _tiposPedido.First(t => t.CodTipoPedido == opcao.Codigo);
				_sessaoService.UltimaInclusao.TipoPedidoProntaEntrega = tipo.Descricao;
				DefinirTipoPedido(tipo);
			},
			campo);
	}

	// ------------------------------------------------------------------ Incluir

	/// <summary>Aviso curto que some sozinho, sem interromper a digitacao.</summary>
	[ObservableProperty] private string avisoRapido = string.Empty;

	private async void AvisarLimite(GradeTamanho tamanho)
	{
		// Na grade por caixa o numero so para de crescer, como no PegadaMV.
		if (Grade is not { EhAvulso: true })
			return;

		var sequencia = ++_sequenciaAviso;
		AvisoRapido = $"Tamanho {tamanho.Descricao}: máximo de {tamanho.Maximo} par(es) disponível(is).";
		await Task.Delay(DuracaoAviso);
		if (sequencia == _sequenciaAviso)
			AvisoRapido = string.Empty;
	}

	[RelayCommand]
	private async Task IncluirAsync()
	{
		if (_incluindo)
			return;

		_incluindo = true;
		try
		{
			await Dialogo.ProtegerAsync(IncluirItensAsync);
		}
		finally
		{
			_incluindo = false;
		}
	}

	private async Task IncluirItensAsync()
	{
		if (Modelo is not { } escolhido || Grade is not { TemPedido: true } pedida || _donoDaGrade != escolhido)
		{
			await Dialogo.AvisarAsync(Texto("ProntaEntregaMsgNenhumItemSelecionado"), Texto("ProntaEntregaAlertaTitulo"));
			return;
		}

		if (Atendimento is not { } atendimento || _sessaoService.UsuarioLogado is not { } usuario)
		{
			await Dialogo.AvisarAsync("Selecione o atendimento primeiro.");
			return;
		}

		// A lista traz produto sem preco na tabela do atendimento, mas ele nao pode ser vendido.
		if (decimal.Truncate(escolhido.PrecoVenda ?? 0) == 0)
		{
			await Dialogo.AvisarAsync(
				$"{Texto("ProntaEntregaMsgPrecoInvalido")} {escolhido.CodProduto} - {escolhido.DescricaoCompleta}!", Texto("ProntaEntregaAlertaTitulo"));
			return;
		}

		if (atendimento.EhGrupo || atendimento.CodPessoaCliente is not { Length: > 0 } cliente)
		{
			await Dialogo.AvisarAsync("Não é possível a inclusão de Pronta Entrega para atendimento de Rede de Clientes.");
			return;
		}

		if (_tipoPedido is not { } tipo)
		{
			await Dialogo.AvisarAsync(Texto("ProdutoDetalheMsgTipoPedidoNaoSelecionado"));
			return;
		}

		List<ItemInclusao> itens;
		if (pedida.EhAvulso)
		{
			(itens, var emFalta, var restante) = await _prontaEntregaService.SepararAvulsosAsync(escolhido, pedida.Avulso);
			if (emFalta is not null)
			{
				await Dialogo.AvisarAsync($"Tamanho {emFalta.Descricao}: só há {restante} par(es) disponível(is). A grade foi atualizada.");
				await AtualizarGradeAsync(escolhido);
				return;
			}
		}
		else
		{
			itens = await _prontaEntregaService.SepararCaixasAsync(escolhido, pedida.Caixas);
		}

		if (itens.Count > 0)
		{
			await _carrinhoService.IncluirProntaEntregaAsync(atendimento, cliente, usuario, new ContextoProntaEntrega(escolhido, tipo, NomeLoja), itens);
			_sessaoService.UltimaInclusao.TipoPedidoProntaEntrega = tipo.Descricao;
			_sessaoService.AvisarCarrinhosAlterados();
		}

		// Grade, linha e totais ja sem o que foi vendido.
		await AtualizarGradeAsync(escolhido);
		if (!escolhido.EhAvulso)
			escolhido.Pares = await _prontaEntregaService.BuscarParesAsync(escolhido);
		else if (_donoDaGrade == escolhido && Grade is { } atualizada)
			escolhido.Pares = atualizada.SaldoAvulso;
		AtualizarTotalPares();
		await AtualizarResumoAsync(escolhido);

		await Dialogo.AvisarAsync($"{itens.Count} {Texto("ProntaEntregaMsgIncluidosSucesso")}", Texto("ProntaEntregaAlertaTitulo"));
	}
}
