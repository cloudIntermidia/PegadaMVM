using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Niveis de filtro em cascata e a lista de opcoes do que esta aberto. Mudar um nivel limpa os da direita.
/// </summary>
public partial class FiltroNiveis : ObservableObject
{
	public const int Maximo = 9;

	private readonly Func<string, IEnumerable<NivelAtributo>, Task<List<NivelAtributo>>> _buscarOpcoes;
	private readonly Func<Task> _consultar;

	private List<NivelConfig> _niveis = [];
	private readonly List<NivelAtributo> _selecionados = [];
	private List<NivelAtributo> _opcoes = [];
	private NivelConfig? _aberto;
	private bool _abrindo;

	/// <param name="buscarOpcoes">Recebe o nivel e o que esta marcado nos anteriores.</param>
	/// <param name="consultar">Chamado pelos niveis configurados para refazer a consulta na hora.</param>
	public FiltroNiveis(Func<string, IEnumerable<NivelAtributo>, Task<List<NivelAtributo>>> buscarOpcoes, Func<Task> consultar)
	{
		_buscarOpcoes = buscarOpcoes;
		_consultar = consultar;
	}

	public IReadOnlyList<NivelBotao> Botoes { get; } = Enumerable.Range(0, Maximo).Select(_ => new NivelBotao()).ToList();

	[ObservableProperty] private bool popupAberto;
	[ObservableProperty] private string pesquisa = string.Empty;
	[ObservableProperty] private IReadOnlyList<NivelAtributo> opcoesVisiveis = [];

	public bool Configurado => _niveis.Count > 0;

	public IReadOnlyList<NivelAtributo> Selecionados => _selecionados.ToList();

	/// <summary>Posicao do nivel aberto, para a view alinhar a lista ao botao.</summary>
	public int IndiceAberto => _aberto is null ? -1 : _niveis.IndexOf(_aberto);

	public void Configurar(IEnumerable<NivelConfig> niveis)
	{
		_niveis = niveis.Take(Maximo).ToList();
		for (var i = 0; i < _niveis.Count; i++)
		{
			Botoes[i].Titulo = _niveis[i].Titulo;
			Botoes[i].Visivel = true;
		}
	}

	/// <summary>Ha selecao a partir da posicao.</summary>
	public bool TemSelecao(int aPartirDe) =>
		_niveis.Skip(aPartirDe).Any(n => _selecionados.Any(f => f.CodNivel == n.CodNivel));

	/// <summary>Opcoes do nivel que estao entre os filtros informados; vazio = todas.</summary>
	public string Descrever(int indice, IEnumerable<NivelAtributo> filtros) =>
		indice < _niveis.Count ? string.Join(", ", filtros.Where(f => f.CodNivel == _niveis[indice].CodNivel).Select(f => f.Descricao).Distinct()) : string.Empty;

	public void Limpar(int aPartirDe = 0)
	{
		for (var i = aPartirDe; i < _niveis.Count; i++)
		{
			_selecionados.RemoveAll(f => f.CodNivel == _niveis[i].CodNivel);
			AtualizarTitulo(i);
		}
	}

	[RelayCommand]
	private Task AbrirAsync(string posicao) => Dialogo.ProtegerAsync(async () =>
	{
		var indice = int.Parse(posicao, CultureInfo.InvariantCulture) - 1;
		if (indice >= _niveis.Count || PopupAberto || _abrindo)
			return;

		_abrindo = true;
		try
		{
			var nivel = _niveis[indice];
			var anteriores = _niveis.Take(indice).Select(n => n.CodNivel).ToHashSet();
			var opcoes = await _buscarOpcoes(nivel.CodNivel, _selecionados.Where(f => anteriores.Contains(f.CodNivel)).ToList());

			foreach (var opcao in opcoes)
				opcao.IsSelected = _selecionados.Any(f => f.CodNivel == opcao.CodNivel && f.CodAtributo == opcao.CodAtributo);

			if (nivel.PermiteMultiplo)
				opcoes.Insert(0, new NivelAtributo { CodNivel = nivel.CodNivel, CodAtributo = "-1", Descricao = Traducao.Instancia["PedidoTela_Global_Todos"] });

			_aberto = nivel;
			_opcoes = opcoes;
			Pesquisa = string.Empty;
			Filtrar();
			PopupAberto = true;
		}
		finally
		{
			_abrindo = false;
		}
	});

	partial void OnPesquisaChanged(string value) => Filtrar();

	private void Filtrar()
	{
		var texto = Pesquisa?.Trim() ?? string.Empty;
		OpcoesVisiveis = texto.Length == 0
			? _opcoes
			: _opcoes.Where(o => CultureInfo.InvariantCulture.CompareInfo.IndexOf(o.Descricao, texto, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToList();
	}

	[RelayCommand]
	private Task SelecionarAsync(NivelAtributo opcao) => Dialogo.ProtegerAsync(async () =>
	{
		if (_aberto is not { } nivel)
			return;

		if (!nivel.PermiteMultiplo)
		{
			foreach (var outra in _opcoes)
				outra.IsSelected = outra == opcao;
		}
		else if (opcao.EhTodos)
		{
			var marcar = !opcao.IsSelected;
			foreach (var outra in _opcoes)
				outra.IsSelected = marcar;
		}
		else
		{
			opcao.IsSelected = !opcao.IsSelected;
			_opcoes[0].IsSelected = _opcoes.Skip(1).All(o => o.IsSelected);
		}

		// Todos marcado = nivel sem filtro.
		_selecionados.RemoveAll(f => f.CodNivel == nivel.CodNivel);
		if (!_opcoes.Any(o => o.EhTodos && o.IsSelected))
			_selecionados.AddRange(_opcoes.Where(o => o.IsSelected));

		var indice = _niveis.IndexOf(nivel);
		AtualizarTitulo(indice);
		Limpar(aPartirDe: indice + 1);

		if (nivel.Recarrega)
		{
			Fechar();
			await _consultar();
		}
	});

	[RelayCommand]
	private void Fechar()
	{
		PopupAberto = false;
		_aberto = null;
	}

	private void AtualizarTitulo(int indice)
	{
		var nivel = _niveis[indice];
		var marcados = _selecionados.Where(f => f.CodNivel == nivel.CodNivel).ToList();
		var resumo = marcados.Count switch
		{
			0 => $"({Traducao.Instancia["CatalogoFiltroTodos"]})",
			1 => marcados[0].Descricao,
			_ => $"{marcados.Count}{Traducao.Instancia["CatalogoFiltroSelecionados"]}",
		};
		Botoes[indice].Titulo = $"{nivel.Titulo}\n{resumo}";
	}
}
