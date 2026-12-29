using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Icones da tira branca do Catalogo que valem tambem para os cards das Combinacoes.</summary>
public record ExibicaoCard(bool Preco, bool Sigla, bool QtdEstoque);

/// <summary>
/// Cores de um modelo (CatalogoCombinacoesPageViewModel do PegadaMV), aberta ao tocar num card do
/// Catalogo. Troca de modelo pela mesma lista que estava na grade, sem voltar para ela.
/// </summary>
public partial class CatalogoCombinacoesViewModel : BaseViewModel, IAcompanhaAtendimento
{
	private readonly CatalogoService _catalogoService;
	private readonly AtendimentoService _atendimentoService;
	private readonly SessaoService _sessaoService;
	private readonly ConteudoNavegacaoService _navegacaoConteudoService;
	private readonly IServiceProvider _serviceProvider;

	private IReadOnlyList<ModeloCatalogo> _modelosGrid = [];
	private ConsultaCatalogo _consulta = new();
	private ExibicaoCard _exibicao = new(false, false, false);
	private Func<ConsultaCatalogo, ExibicaoCard>? _atualizarParaAtendimento;
	private ModeloCatalogo? _modelo;
	private Task _carga = Task.CompletedTask;

	[ObservableProperty]
	private string referenciaModelo = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TemProdutos))]
	private IReadOnlyList<ModeloCatalogo> produtos = [];

	public bool TemProdutos => Produtos.Count > 0;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TemDiferenciais), nameof(TemVariosDiferenciais), nameof(ImagemBotaoDiferenciais))]
	private IReadOnlyList<Diferencial> diferenciais = [];

	public bool TemDiferenciais => Diferenciais.Count > 0;

	public bool TemVariosDiferenciais => Diferenciais.Count > 1;

	public ImageSource? ImagemBotaoDiferenciais => Diferenciais.FirstOrDefault()?.Miniatura;

	/// <summary>Imagem grande do painel; so carregada com ele aberto.</summary>
	[ObservableProperty]
	private ImageSource? imagemDiferencial;

	[ObservableProperty]
	private bool diferenciaisVisivel;

	public CatalogoCombinacoesViewModel(
		CatalogoService catalogoService,
		AtendimentoService atendimentoService,
		SessaoService sessaoService,
		ConteudoNavegacaoService navegacaoConteudoService,
		IServiceProvider serviceProvider)
	{
		_catalogoService = catalogoService;
		_atendimentoService = atendimentoService;
		_sessaoService = sessaoService;
		_navegacaoConteudoService = navegacaoConteudoService;
		_serviceProvider = serviceProvider;
	}

	/// <summary>
	/// modelosGrid e a lista que estava na tela (para trocar de modelo); consulta e a que a trouxe.
	/// atualizarParaAtendimento passa a consulta para o atendimento em uso.
	/// </summary>
	public Task CarregarAsync(ModeloCatalogo modelo, IReadOnlyList<ModeloCatalogo> modelosGrid, ConsultaCatalogo consulta, ExibicaoCard exibicao,
		Func<ConsultaCatalogo, ExibicaoCard> atualizarParaAtendimento)
	{
		_atualizarParaAtendimento = atualizarParaAtendimento;
		_modelosGrid = modelosGrid;
		_consulta = consulta;
		_exibicao = exibicao;
		return CarregarModeloAsync(modelo);
	}

	public Task AoAlterarAtendimentoAsync() => RecarregarAsync();

	/// <summary>As mesmas cores com preco, favoritos e filtros do atendimento em uso.</summary>
	private async Task<IReadOnlyList<ModeloCatalogo>> RecarregarAsync()
	{
		await _carga.ContinueWith(_ => { }, TaskScheduler.Default);
		if (_modelo is { } modelo && _atualizarParaAtendimento is { } atualizar)
		{
			_exibicao = atualizar(_consulta);
			await CarregarModeloAsync(modelo);
		}

		return Produtos;
	}

	private Task CarregarModeloAsync(ModeloCatalogo modelo) => IsBusy ? Task.CompletedTask : _carga = BuscarCoresAsync(modelo);

	private async Task BuscarCoresAsync(ModeloCatalogo modelo)
	{
		IsBusy = true;
		try
		{
			var resultado = await _catalogoService.BuscarProdutosPorModeloAsync(modelo.CodModelo, modelo.CodProduto, _consulta);
			foreach (var produto in resultado)
			{
				produto.MostraPreco = _exibicao.Preco;
				produto.MostraSigla = _exibicao.Sigla;
				produto.MostraQtdEstoque = _exibicao.QtdEstoque;
			}

			_modelo = modelo;
			ReferenciaModelo = modelo.CodModelo;
			Diferenciais = [];
			Produtos = resultado;
		}
		finally
		{
			IsBusy = false;
		}

		// O botao entra depois da lista, sem segurar a abertura da tela.
		_ = CarregarDiferenciaisAsync(modelo.CodModelo);
	}

	private async Task CarregarDiferenciaisAsync(string codModelo)
	{
		try
		{
			var resultado = await _catalogoService.BuscarDiferenciaisAsync(codModelo, Traducao.Instancia.Idioma);

			// Ja trocou de modelo enquanto as imagens carregavam.
			if (codModelo == ReferenciaModelo)
				Diferenciais = resultado;
		}
		catch (Exception ex)
		{
			// Sem os diferenciais a tela continua util: so nao aparece o botao.
			System.Diagnostics.Debug.WriteLine($"Diferenciais {codModelo}: {ex.Message}");
		}
	}

	[RelayCommand]
	private void AlternarDiferenciais()
	{
		DiferenciaisVisivel = !DiferenciaisVisivel;
		ImagemDiferencial = DiferenciaisVisivel ? Diferenciais.FirstOrDefault()?.Inteira : null;
	}

	[RelayCommand]
	private void SelecionarDiferencial(Diferencial diferencial) => ImagemDiferencial = diferencial.Inteira;

	[RelayCommand]
	private void Voltar() => _navegacaoConteudoService.Voltar();

	[RelayCommand]
	private Task AnteriorAsync() => TrocarModeloAsync(-1);

	[RelayCommand]
	private Task ProximoAsync() => TrocarModeloAsync(1);

	/// <summary>Com o painel de diferenciais aberto o modelo nao troca por baixo dele.</summary>
	private Task TrocarModeloAsync(int passo) => Dialogo.ProtegerAsync(async () =>
	{
		if (DiferenciaisVisivel)
			return;

		var atual = _modelosGrid.ToList().FindIndex(m => m.CodModelo == ReferenciaModelo);
		var destino = atual + passo;
		if (atual >= 0 && destino >= 0 && destino < _modelosGrid.Count)
			await CarregarModeloAsync(_modelosGrid[destino]);
	});

	/// <summary>Estrela do card: aqui marca so a cor tocada (na grade de modelos marca todas).</summary>
	[RelayCommand]
	private Task AlternarFavoritoAsync(ModeloCatalogo produto) => Dialogo.ProtegerAsync(async () =>
	{
		if (_sessaoService.AtendimentoAtual is not { } atendimento)
		{
			await Dialogo.AvisarAsync(Traducao.Instancia["CatalogoMsgSemAtendimentoInclusao"], Traducao.Instancia["GlobalTituloAtencao"]);
			return;
		}

		produto.ItemChecado = await _atendimentoService.AlternarFavoritoAsync(atendimento.CodAtendimento, produto.CodProduto);
	});

	[RelayCommand]
	private Task AbrirDetalheAsync(ModeloCatalogo produto) => Dialogo.ProtegerAsync(async () =>
	{
		var view = _serviceProvider.GetRequiredService<ProdutoDetalheView>();
		await ((ProdutoDetalheViewModel)view.BindingContext).CarregarAsync(produto, Produtos, RecarregarAsync);
		_navegacaoConteudoService.NavegarPara(view);
	});
}
