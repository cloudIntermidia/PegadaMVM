using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Services.Pdf;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Tela de Catalogo - porte do CatalogoPageViewModel do PegadaMV: barra de niveis e painel de filtros
/// (TBT_NIVEL, em cascata), tabela de preco do atendimento e a grade de modelos. A tela comeca vazia; a
/// consulta sai da lupa, do fechamento de um filtro alterado ou do OK do painel.
/// </summary>
public partial class CatalogoViewModel : BaseViewModel
{
	private const string NomeApp = "Pegada";
	private const string NivelTipoCatalogo = "9";
	private const string TipoDisponivelVenda = "1";
	private const int MaximoNiveis = 12;

	/// <summary>Os seis primeiros niveis ficam na barra; o resto, no painel de filtros.</summary>
	public const int NiveisNaBarra = 6;

	private static readonly string[] NiveisDoIconeFiltro = ["7", "8", "10", "11", "12"];

	private readonly NivelService _nivelService;
	private readonly CatalogoService _catalogoService;
	private readonly TabelaPrecoService _tabelaPrecoService;
	private readonly AtendimentoService _atendimentoService;
	private readonly ConteudoNavegacaoService _navegacaoConteudoService;
	private readonly IServiceProvider _serviceProvider;
	private readonly SessaoService _sessaoService;
	private readonly RelatorioCatalogoService _relatorioService;

	private List<NivelConfig> _niveis = [];
	private readonly List<NivelAtributo> _selecionados = [];
	private List<NivelAtributo> _opcoesNivel = [];
	private NivelConfig? _nivelAberto;
	private bool _selecaoMudou;

	private string? _codTabelaPadrao;
	private bool _precoExigeAtendimento;
	private bool _consultaExigeAtendimento;

	private ConsultaCatalogo? _ultimaConsulta;
	private int _sequenciaConsulta;
	private bool _telaVisivel;
	private bool _consultaPendente;

	/// <summary>Botoes dos 12 niveis, na ordem configurada.</summary>
	public IReadOnlyList<NivelBotao> BotoesNivel { get; } = Enumerable.Range(0, MaximoNiveis).Select(_ => new NivelBotao()).ToList();

	public OpcaoCatalogo Favoritos { get; } = new("CatalogoFiltroFavoritos");
	public OpcaoCatalogo CampeaoVenda { get; } = new("CatalogoFiltroCampeaoVenda");
	public OpcaoCatalogo Recomendacao { get; } = new("CatalogoFiltroRecomendacao");
	public OpcaoCatalogo Novidade { get; } = new("CatalogoFiltroNovidade");
	public OpcaoCatalogo Midia { get; } = new("CatalogoFiltroMidia");
	public OpcaoCatalogo MidiaAuxiliar { get; } = new("CatalogoFiltroMidiaAux");
	public OpcaoCatalogo Promocional { get; } = new("CatalogoFiltroPromocional");
	public OpcaoCatalogo SomenteVendaEstoque { get; } = new("CatalogoFiltroSomenteVendaEstoque");
	public OpcaoCatalogo EstoqueCaixa { get; } = new("CatalogoFiltroEstCaixa");
	public OpcaoCatalogo EstoqueAvulso { get; } = new("CatalogoFiltroEstAvulso");
	public OpcaoCatalogo EstoqueFuturo { get; } = new("CatalogoFiltroEstFuturo");

	/// <summary>Checks do painel, na ordem do PegadaIOS.</summary>
	public IReadOnlyList<OpcaoCatalogo> OpcoesFiltro { get; }

	[ObservableProperty] private bool isMaisFiltrosAberto;
	[ObservableProperty] private string filtroPesquisa = string.Empty;

	/// <summary>Icone ao lado de FILTROS: ha algo filtrado dentro do painel.</summary>
	[ObservableProperty] private bool filtroAtivo;

	[ObservableProperty] private bool popupNivelAberto;
	[ObservableProperty] private string pesquisaNivel = string.Empty;
	[ObservableProperty] private IReadOnlyList<NivelAtributo> opcoesNivelVisiveis = [];

	[ObservableProperty] private bool popupTabelaAberto;
	[ObservableProperty] private IReadOnlyList<TabelaPreco> tabelasPreco = [];
	[ObservableProperty] private string? tabelaPrecoSelecionada;

	[ObservableProperty] private string referenciasEncontradas = Texto("CatalogoLblReferencias");

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TemModelos))]
	private IReadOnlyList<ModeloCatalogo> modelos = [];

	public bool TemModelos => Modelos.Count > 0;

	[ObservableProperty] private bool isPossuiPreco = true;
	[ObservableProperty] private bool isPossuiSigla = true;
	[ObservableProperty] private bool isPossuiEstoque = true;
	[ObservableProperty] private bool exibirPreco = true;

	public CatalogoViewModel(
		NivelService nivelService,
		CatalogoService catalogoService,
		TabelaPrecoService tabelaPrecoService,
		AtendimentoService atendimentoService,
		ConteudoNavegacaoService navegacaoConteudoService,
		IServiceProvider serviceProvider,
		SessaoService sessaoService,
		RelatorioCatalogoService relatorioService)
	{
		_nivelService = nivelService;
		_catalogoService = catalogoService;
		_tabelaPrecoService = tabelaPrecoService;
		_atendimentoService = atendimentoService;
		_navegacaoConteudoService = navegacaoConteudoService;
		_serviceProvider = serviceProvider;
		_sessaoService = sessaoService;
		_relatorioService = relatorioService;

		OpcoesFiltro =
		[
			Favoritos, CampeaoVenda, Recomendacao, Novidade, Midia, MidiaAuxiliar, Promocional,
			SomenteVendaEstoque, EstoqueCaixa, EstoqueAvulso, EstoqueFuturo,
		];

		_sessaoService.AtendimentoAlterado += AoAlterarAtendimento;
		_atendimentoService.FavoritosLimpos += AoLimparFavoritos;
	}

	private Atendimento? Atendimento => _sessaoService.AtendimentoAtual;

	private static string Texto(string chave) => Traducao.Instancia[chave];

	private static Task AvisarAsync(string mensagem, string titulo = NomeApp)
	{
		var pagina = Application.Current?.Windows.FirstOrDefault()?.Page;
		return pagina?.DisplayAlert(titulo, mensagem, "OK") ?? Task.CompletedTask;
	}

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

	// ------------------------------------------------------------------ Entrada e saida da tela

	/// <summary>A view entrou na tela: na primeira vez carrega os niveis; nas seguintes, a consulta que ficou pendente.</summary>
	[RelayCommand]
	private Task AparecerAsync() => ProtegerAsync(async () =>
	{
		_telaVisivel = true;

		if (_niveis.Count == 0)
		{
			await CarregarConfiguracaoAsync();
			return;
		}

		if (_consultaPendente)
		{
			_consultaPendente = false;
			if (Atendimento is not null && TemModelos)
				await RefazerParaAtendimentoAsync();
			return;
		}

		// Tabela trocada em outra tela: os cards ainda estao com o preco da anterior.
		if (Atendimento is { } atendimento && TemModelos && _ultimaConsulta is { } ultima && ultima.CodTabelaPreco != CodTabela(atendimento))
		{
			await AtualizarDescricaoTabelaAsync();
			await RepetirUltimaConsultaAsync();
			return;
		}

		await AtualizarFavoritosAsync();
	});

	/// <summary>Voltando das Combinacoes ou do Detalhe, uma cor pode ter sido marcada ou desmarcada la.</summary>
	private async Task AtualizarFavoritosAsync()
	{
		if (!TemModelos || Atendimento is not { } atendimento)
			return;

		var favoritos = await _atendimentoService.BuscarModelosFavoritosAsync(atendimento.CodAtendimento);
		foreach (var modelo in Modelos)
			modelo.ItemChecado = favoritos.Contains(modelo.CodModelo);
	}

	public void Desaparecer() => _telaVisivel = false;

	private async Task CarregarConfiguracaoAsync()
	{
		var codMarca = _sessaoService.UsuarioLogado?.CodMarca;

		_niveis = (await _nivelService.GetConfiguracaoNivelAsync(codMarca)).Take(MaximoNiveis).ToList();
		for (var i = 0; i < _niveis.Count; i++)
		{
			BotoesNivel[i].Titulo = _niveis[i].Titulo;
			BotoesNivel[i].Visivel = true;
		}

		SelecionarDisponivelVenda();

		_codTabelaPadrao = (await _tabelaPrecoService.BuscarTabelaPadraoAsync(codMarca))?.CodTabelaPreco;
		_precoExigeAtendimento = await _catalogoService.PrecoExigeAtendimentoAsync();
		_consultaExigeAtendimento = await _catalogoService.ConsultaExigeAtendimentoAsync(codMarca);

		await AtualizarDescricaoTabelaAsync();
	}

	/// <summary>O catalogo abre filtrado pelo que esta disponivel para venda (PreCarregaTipoCatalogo).</summary>
	private void SelecionarDisponivelVenda()
	{
		var indice = _niveis.FindIndex(n => n.CodNivel == NivelTipoCatalogo);
		if (indice < 0)
			return;

		_selecionados.RemoveAll(f => f.CodNivel == NivelTipoCatalogo);
		_selecionados.Add(new NivelAtributo
		{
			CodNivel = NivelTipoCatalogo,
			CodAtributo = TipoDisponivelVenda,
			Descricao = Texto("CatalogoLblDispVenda"),
			Ordem = _niveis[indice].Ordem ?? 0,
		});
		AtualizarTituloNivel(indice);
	}

	// ------------------------------------------------------------------ Atendimento

	private async void AoAlterarAtendimento()
	{
		// O logoff limpa a sessao: esta tela sai de uso e nao pode continuar presa ao evento.
		if (_sessaoService.UsuarioLogado is null)
		{
			_sessaoService.AtendimentoAlterado -= AoAlterarAtendimento;
			_atendimentoService.FavoritosLimpos -= AoLimparFavoritos;
			return;
		}

		if (_niveis.Count == 0)
			return;

		await ProtegerAsync(async () =>
		{
			PopupTabelaAberto = false;
			await AtualizarDescricaoTabelaAsync();

			if (Atendimento is null)
			{
				_consultaPendente = false;
				LimparLista();
			}
			else if (!_telaVisivel)
			{
				// Escondida, nao disputa o banco com a tela em uso; consulta ao voltar.
				_consultaPendente = true;
			}
			else if (TemModelos)
			{
				await RefazerParaAtendimentoAsync();
			}
		});
	}

	/// <summary>Estrela da Selecao de Atendimento: apaga os coracoes da grade se o atendimento limpo for o atual.</summary>
	private async void AoLimparFavoritos(string codAtendimento)
	{
		if (codAtendimento != Atendimento?.CodAtendimento || !TemModelos)
			return;

		foreach (var modelo in Modelos)
			modelo.ItemChecado = false;

		if (_telaVisivel)
			await ProtegerAsync(RepetirUltimaConsultaAsync);
	}

	/// <summary>Outro cliente: volta os niveis ao padrao e consulta com a tabela dele.</summary>
	private Task RefazerParaAtendimentoAsync()
	{
		LimparNiveis(aPartirDe: 0, inclusiveTipoCatalogo: true);
		SelecionarDisponivelVenda();
		return ConsultarAsync(MontarConsulta());
	}

	private void LimparLista()
	{
		_sequenciaConsulta++;
		_ultimaConsulta = null;
		Modelos = [];
		ReferenciasEncontradas = Texto("CatalogoLblReferencias");
	}

	private async Task AtualizarDescricaoTabelaAsync()
	{
		var atendimento = Atendimento;
		var tabela = await _tabelaPrecoService.BuscarTabelaPorCodigoAsync(atendimento?.CodTabelaPreco);
		if (atendimento == Atendimento)
			TabelaPrecoSelecionada = tabela?.Descricao;
	}

	private static string CodTabela(Atendimento atendimento) =>
		string.IsNullOrEmpty(atendimento.CodTabelaPreco) ? ConsultaCatalogo.SemTabela : atendimento.CodTabelaPreco;

	// ------------------------------------------------------------------ Niveis

	/// <summary>Posicao (0 a 11) do nivel aberto, para a view alinhar o popup ao botao.</summary>
	public int IndiceNivelAberto => _nivelAberto is null ? -1 : _niveis.IndexOf(_nivelAberto);

	[RelayCommand]
	private Task AbrirNivelAsync(string posicao) => ProtegerAsync(async () =>
	{
		var indice = int.Parse(posicao, CultureInfo.InvariantCulture) - 1;
		if (indice >= _niveis.Count || PopupNivelAberto)
			return;

		var nivel = _niveis[indice];
		var anteriores = _niveis.Take(indice).Select(n => n.CodNivel).ToHashSet();
		var opcoes = await _nivelService.GetNivelAsync(nivel.CodNivel, _selecionados.Where(f => anteriores.Contains(f.CodNivel)));

		foreach (var opcao in opcoes)
			opcao.IsSelected = _selecionados.Any(f => f.CodNivel == opcao.CodNivel && f.CodAtributo == opcao.CodAtributo);

		if (nivel.PermiteMultiplo)
			opcoes.Insert(0, new NivelAtributo { CodNivel = nivel.CodNivel, CodAtributo = "-1", Descricao = Texto("CatalogoFiltroTodos"), Ordem = nivel.Ordem ?? 0 });

		_nivelAberto = nivel;
		_opcoesNivel = opcoes;
		PesquisaNivel = string.Empty;
		FiltrarOpcoesNivel();
		PopupNivelAberto = true;
	});

	partial void OnPesquisaNivelChanged(string value) => FiltrarOpcoesNivel();

	private void FiltrarOpcoesNivel()
	{
		var pesquisa = PesquisaNivel?.Trim() ?? string.Empty;
		OpcoesNivelVisiveis = pesquisa.Length == 0
			? _opcoesNivel
			: _opcoesNivel.Where(o => CultureInfo.InvariantCulture.CompareInfo.IndexOf(o.Descricao, pesquisa, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToList();
	}

	[RelayCommand]
	private Task SelecionarOpcaoNivelAsync(NivelAtributo opcao) => ProtegerAsync(async () =>
	{
		if (_nivelAberto is not { } nivel)
			return;

		if (!nivel.PermiteMultiplo)
		{
			foreach (var outra in _opcoesNivel)
				outra.IsSelected = outra == opcao;
		}
		else if (opcao.EhTodos)
		{
			var marcar = !opcao.IsSelected;
			foreach (var outra in _opcoesNivel)
				outra.IsSelected = marcar;
		}
		else
		{
			opcao.IsSelected = !opcao.IsSelected;
			_opcoesNivel[0].IsSelected = _opcoesNivel.Skip(1).All(o => o.IsSelected);
		}

		// TODOS marcado = nivel sem filtro.
		_selecionados.RemoveAll(f => f.CodNivel == nivel.CodNivel);
		if (!_opcoesNivel.Any(o => o.EhTodos && o.IsSelected))
			_selecionados.AddRange(_opcoesNivel.Where(o => o.IsSelected));

		var indice = _niveis.IndexOf(nivel);
		for (var i = 0; i < _niveis.Count; i++)
			AtualizarTituloNivel(i);
		LimparNiveis(aPartirDe: indice + 1, inclusiveTipoCatalogo: false);
		_selecaoMudou = true;

		if (nivel.Recarrega)
		{
			FecharPopup();
			_selecaoMudou = false;
			await PesquisarAsync();
		}
	});

	/// <summary>Toque fora ou OK. Dentro do painel de filtros a consulta espera o OK do painel.</summary>
	[RelayCommand]
	private async Task FecharNivelAsync()
	{
		FecharPopup();

		if (!IsMaisFiltrosAberto && _selecaoMudou)
		{
			_selecaoMudou = false;
			await PesquisarAsync();
		}
	}

	private void FecharPopup()
	{
		PopupNivelAberto = false;
		_nivelAberto = null;
	}

	/// <summary>Mudar um nivel invalida a escolha dos seguintes; o Tipo Catalogo so sai no Limpar.</summary>
	private void LimparNiveis(int aPartirDe, bool inclusiveTipoCatalogo)
	{
		for (var i = aPartirDe; i < _niveis.Count; i++)
		{
			var codNivel = _niveis[i].CodNivel;
			if (codNivel == NivelTipoCatalogo && !inclusiveTipoCatalogo)
				continue;

			_selecionados.RemoveAll(f => f.CodNivel == codNivel);
			AtualizarTituloNivel(i);
		}
	}

	private void AtualizarTituloNivel(int indice)
	{
		var nivel = _niveis[indice];
		var selecionados = _selecionados.Where(f => f.CodNivel == nivel.CodNivel).ToList();
		var resumo = selecionados.Count switch
		{
			0 => $"({Texto("CatalogoFiltroTodos")})",
			1 => selecionados[0].Descricao,
			_ => $"{selecionados.Count}{Texto("CatalogoFiltroSelecionados")}",
		};
		BotoesNivel[indice].Titulo = $"{nivel.Titulo}\n{resumo}";
	}

	// ------------------------------------------------------------------ Painel de filtros

	[RelayCommand]
	private void AbrirMaisFiltros() => IsMaisFiltrosAberto = true;

	[RelayCommand]
	private static void AlternarOpcao(OpcaoCatalogo opcao) => opcao.Marcado = !opcao.Marcado;

	[RelayCommand]
	private void LimparPesquisa() => FiltroPesquisa = string.Empty;

	/// <summary>Zera pesquisa, checks e todos os niveis; quem consulta e o OK.</summary>
	[RelayCommand]
	private void LimparTodosFiltros()
	{
		FiltroPesquisa = string.Empty;
		foreach (var opcao in OpcoesFiltro)
			opcao.Marcado = false;

		LimparNiveis(aPartirDe: 0, inclusiveTipoCatalogo: true);
	}

	// ------------------------------------------------------------------ Consulta

	/// <summary>Lupa, OK do painel e Enter na pesquisa.</summary>
	[RelayCommand]
	private Task PesquisarAsync() => ProtegerAsync(async () =>
	{
		if (IsMaisFiltrosAberto)
		{
			FiltroAtivo = !string.IsNullOrWhiteSpace(FiltroPesquisa)
				|| OpcoesFiltro.Any(o => o.Marcado)
				|| _selecionados.Any(f => NiveisDoIconeFiltro.Contains(f.CodNivel)
					|| (f.CodNivel == NivelTipoCatalogo && int.TryParse(f.CodAtributo, out var tipo) && tipo > 0));
			IsMaisFiltrosAberto = false;
			_selecaoMudou = false;
		}

		await ConsultarAsync(MontarConsulta());
	});

	private ConsultaCatalogo MontarConsulta() => new()
	{
		Filtros = _selecionados.ToList(),
		Pesquisa = FiltroPesquisa,
		Favoritos = Favoritos.Marcado,
		CampeaoVenda = CampeaoVenda.Marcado,
		Recomendacao = Recomendacao.Marcado,
		Novidade = Novidade.Marcado,
		Midia = Midia.Marcado,
		MidiaAuxiliar = MidiaAuxiliar.Marcado,
		Promocional = Promocional.Marcado,
		SomenteVendaEstoque = SomenteVendaEstoque.Marcado,
		EstoqueCaixa = EstoqueCaixa.Marcado,
		EstoqueAvulso = EstoqueAvulso.Marcado,
		EstoqueFuturo = EstoqueFuturo.Marcado,
	};

	private Task RepetirUltimaConsultaAsync() => ConsultarAsync(_ultimaConsulta ?? MontarConsulta());

	private void AtualizarExibirPreco()
	{
		if (_precoExigeAtendimento)
			ExibirPreco = Atendimento is not null;
	}

	private void AplicarAtendimento(ConsultaCatalogo consulta)
	{
		var atendimento = Atendimento;
		consulta.CodAtendimento = atendimento?.CodAtendimento;
		consulta.CodPessoaCliente = atendimento?.CodPessoaCliente;
		consulta.CodTabelaPreco = atendimento is null ? _codTabelaPadrao ?? ConsultaCatalogo.SemTabela : CodTabela(atendimento);
	}

	private ExibicaoCard CriarExibicao() => new(ExibirPreco && Atendimento is not null, IsPossuiSigla, IsPossuiEstoque);

	/// <summary>Atendimento trocado com as Combinacoes ou o Detalhe abertos: a consulta deles passa para o cliente novo.</summary>
	private ExibicaoCard AtualizarParaAtendimento(ConsultaCatalogo consulta)
	{
		AtualizarExibirPreco();
		AplicarAtendimento(consulta);
		return CriarExibicao();
	}

	/// <summary>Cliente, tabela e "possui preco" sao sempre os do momento, mesmo ao repetir a ultima consulta.</summary>
	private async Task ConsultarAsync(ConsultaCatalogo consulta)
	{
		var atendimento = Atendimento;
		AtualizarExibirPreco();

		if (_consultaExigeAtendimento && atendimento is null)
		{
			await AvisarAsync(Texto("CatalogoMsgSemAtendimentoSelecionado"));
			return;
		}

		AplicarAtendimento(consulta);
		consulta.SomenteComPreco = IsPossuiPreco;
		_ultimaConsulta = consulta;

		// So a consulta mais recente vale: uma antiga que termine depois traria precos da tabela anterior.
		var sequencia = ++_sequenciaConsulta;
		List<ModeloCatalogo> resultado;
		IsBusy = true;
		try
		{
			resultado = await _catalogoService.BuscarModelosAsync(consulta);

			var favoritos = atendimento is null ? [] : await _atendimentoService.BuscarModelosFavoritosAsync(atendimento.CodAtendimento);
			foreach (var modelo in resultado)
				modelo.ItemChecado = favoritos.Contains(modelo.CodModelo);
		}
		finally
		{
			if (sequencia == _sequenciaConsulta)
				IsBusy = false;
		}

		if (sequencia != _sequenciaConsulta)
			return;

		foreach (var modelo in resultado)
		{
			modelo.MostraSigla = IsPossuiSigla;
			modelo.MostraQtdEstoque = IsPossuiEstoque;
			modelo.MostraPreco = ExibirPreco && atendimento is not null;
		}

		Modelos = resultado;
		ReferenciasEncontradas = string.Format(
			Texto(consulta.Favoritos ? "CatalogoModelosDesejados" : "CatalogoModelosEncontrados"), resultado.Count);

		if (resultado.Count == 0)
			await AvisarAsync(Texto("CatalogoMsgNenhumModeloEncontrado"));
	}

	// ------------------------------------------------------------------ Tira branca

	[RelayCommand]
	private Task AbrirTabelaPrecoAsync() => ProtegerAsync(async () =>
	{
		if (Atendimento is not { CodPessoaCliente.Length: > 0 } atendimento)
		{
			await AvisarAsync(Texto("CatalogoMsgSelecioneClienteTabelaPreco"));
			return;
		}

		TabelasPreco = await _tabelaPrecoService.BuscarTabelasDoClienteAsync(atendimento.CodPessoaCliente);
		PopupTabelaAberto = TabelasPreco.Count > 0;
	});

	[RelayCommand]
	private void FecharTabelaPreco() => PopupTabelaAberto = false;

	/// <summary>A tabela escolhida fica gravada no atendimento, para as outras telas e a proxima abertura do app.</summary>
	[RelayCommand]
	private Task SelecionarTabelaPrecoAsync(TabelaPreco tabela) => ProtegerAsync(async () =>
	{
		PopupTabelaAberto = false;
		if (Atendimento is not { } atendimento)
			return;

		await _atendimentoService.AtualizarTabelaPrecoAsync(atendimento.CodAtendimento, tabela.CodTabelaPreco);
		atendimento.CodTabelaPreco = tabela.CodTabelaPreco;
		TabelaPrecoSelecionada = tabela.Descricao;

		await ConsultarAsync(MontarConsulta());
	});

	/// <summary>So modelos com preco na tabela: muda o resultado, entao refaz a consulta.</summary>
	[RelayCommand]
	private Task AlternarPossuiPrecoAsync() => ProtegerAsync(async () =>
	{
		if (Atendimento is null)
		{
			await AvisarAsync(Texto("CatalogoMsgAtendimentoParaPrecos"));
			return;
		}

		IsPossuiPreco = !IsPossuiPreco;
		await ConsultarAsync(MontarConsulta());
	});

	[RelayCommand]
	private void AlternarSigla()
	{
		IsPossuiSigla = !IsPossuiSigla;
		foreach (var modelo in Modelos)
			modelo.MostraSigla = IsPossuiSigla;
	}

	[RelayCommand]
	private void AlternarEstoque()
	{
		IsPossuiEstoque = !IsPossuiEstoque;
		foreach (var modelo in Modelos)
			modelo.MostraQtdEstoque = IsPossuiEstoque;
	}

	/// <summary>Cifrao: mostra ou esconde os precos dos cards.</summary>
	[RelayCommand]
	private async Task AlternarExibirPrecoAsync()
	{
		if (_precoExigeAtendimento && Atendimento is null)
		{
			ExibirPreco = false;
			await AvisarAsync(Texto("CatalogoMsgAtendimentoParaPrecos"));
		}
		else
		{
			ExibirPreco = !ExibirPreco;
		}

		foreach (var modelo in Modelos)
			modelo.MostraPreco = ExibirPreco;
	}

	// ------------------------------------------------------------------ Imprimir

	[ObservableProperty] private bool popupImpressaoAberto;

	/// <summary>As marcacoes ficam de uma impressao para a outra.</summary>
	[ObservableProperty] private bool quebraPaginaPorModelo = true;

	/// <summary>Desligado = "Gerar PDF"; os dois se excluem.</summary>
	[ObservableProperty] private bool enviaPlanilha;

	[ObservableProperty] private bool exibePrecoPdf;
	[ObservableProperty] private bool exibeIconesPdf;
	[ObservableProperty] private bool exibeEstoquePdf;
	[ObservableProperty] private string emailPlanilha = string.Empty;

	/// <summary>Texto da espera durante a impressao ou o envio; nulo quando nao ha nenhum.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Imprimindo))]
	private string? mensagemImpressao;

	public bool Imprimindo => MensagemImpressao is not null;

	[RelayCommand]
	private async Task ImprimirAsync()
	{
		if (TemModelos)
			PopupImpressaoAberto = true;
		else
			await AvisarAsync(Texto("CatalogoMsgNenhumModeloFiltrado"), Texto("GlobalTituloAtencao"));
	}

	[RelayCommand]
	private void FecharImpressao() => PopupImpressaoAberto = false;

	[RelayCommand]
	private void EscolherPdf() => EnviaPlanilha = false;

	[RelayCommand]
	private void EscolherPlanilha() => EnviaPlanilha = true;

	[RelayCommand]
	private void AlternarPrecoPdf() => ExibePrecoPdf = !ExibePrecoPdf;

	[RelayCommand]
	private void AlternarIconesPdf() => ExibeIconesPdf = !ExibeIconesPdf;

	[RelayCommand]
	private void AlternarEstoquePdf() => ExibeEstoquePdf = !ExibeEstoquePdf;

	[RelayCommand]
	private async Task ConfirmarImpressaoAsync()
	{
		var email = EmailPlanilha.Trim();
		if (EnviaPlanilha && email.Length == 0)
		{
			await AvisarAsync(Texto("CatalogoMsgPreenchaEmail"));
			return;
		}

		PopupImpressaoAberto = false;
		if (_ultimaConsulta is not { } consulta)
			return;

		try
		{
			if (EnviaPlanilha)
				await EnviarPlanilhaAsync(consulta, email);
			else
				await GerarPdfAsync(consulta);
		}
		catch (Exception ex)
		{
			await AvisarAsync(ex.Message, Texto("CatalogoTituloImpressao"));
		}
	}

	private async Task GerarPdfAsync(ConsultaCatalogo consulta)
	{
		var opcoes = new OpcoesPdfCatalogo(QuebraPaginaPorModelo, ExibePrecoPdf, ExibeIconesPdf, ExibeEstoquePdf);
		var arquivo = await EsperarAsync("GerenciamentoVMMessageBuscandoDados", () => _relatorioService.GerarPdfAsync(consulta, opcoes));

		if (arquivo is null)
			await AvisarAsync(Texto("CatalogoMsgNenhumModeloEncontrado"));
		else
			await VisualizadorPdf.AbrirAsync(arquivo);
	}

	private async Task EnviarPlanilhaAsync(ConsultaCatalogo consulta, string email)
	{
		var retorno = await EsperarAsync("CatalogoMsgEnviandoCatalogo", () => _relatorioService.EnviarPlanilhaAsync(consulta, email));

		var mensagem = retorno switch
		{
			null => Texto("CatalogoMsgExcelExcedeuTamanho"),
			{ Sucesso: true } => Texto("CatalogoMsgCatalogoEnviado"),
			_ => $"{Texto("CatalogoMsgErroEnvioCatalogo")}: \n {retorno.Excecao}",
		};
		await AvisarAsync(mensagem, Texto("CatalogoTituloEnvioCatalogo"));
	}

	private async Task<T> EsperarAsync<T>(string chaveMensagem, Func<Task<T>> acao)
	{
		MensagemImpressao = Texto(chaveMensagem);
		try
		{
			return await acao();
		}
		finally
		{
			MensagemImpressao = null;
		}
	}

	// ------------------------------------------------------------------ Cards

	[RelayCommand]
	private Task AlternarFavoritoAsync(ModeloCatalogo modelo) => ProtegerAsync(async () =>
	{
		if (Atendimento is not { } atendimento)
		{
			await AvisarAsync(Texto("CatalogoMsgSemAtendimentoInclusao"), Texto("GlobalTituloAtencao"));
			return;
		}

		var favorito = !modelo.ItemChecado;
		await _atendimentoService.MarcarModeloFavoritoAsync(atendimento.CodAtendimento, modelo.CodModelo, favorito);
		modelo.ItemChecado = favorito;
	});

	/// <summary>Toque no card: cores do modelo, com os mesmos filtros da consulta que o trouxe.</summary>
	[RelayCommand]
	private Task AbrirCombinacoesAsync(ModeloCatalogo modelo) => ProtegerAsync(async () =>
	{
		var view = _serviceProvider.GetRequiredService<CatalogoCombinacoesView>();
		var viewModel = (CatalogoCombinacoesViewModel)view.BindingContext;

		await viewModel.CarregarAsync(modelo, Modelos, _ultimaConsulta ?? MontarConsulta(), CriarExibicao(), AtualizarParaAtendimento);

		_navegacaoConteudoService.NavegarPara(view);
	});
}
