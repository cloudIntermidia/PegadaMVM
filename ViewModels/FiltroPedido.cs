using CommunityToolkit.Mvvm.ComponentModel;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Filtro de varias opcoes do painel "+ Filtros": o titulo mostra "Todos" ou quantas estao marcadas.</summary>
public partial class FiltroMultiplo : ObservableObject
{
	private readonly string _chaveTitulo;
	private readonly List<string> _codigos = [];

	[ObservableProperty]
	private string titulo = string.Empty;

	public FiltroMultiplo(string chaveTitulo)
	{
		_chaveTitulo = chaveTitulo;
		AtualizarTitulo();
	}

	public IReadOnlyList<string> Codigos => _codigos;

	public void Limpar()
	{
		_codigos.Clear();
		AtualizarTitulo();
	}

	public Task AbrirAsync(IEnumerable<OpcaoFiltro> opcoes) =>
		SelecaoOpcoesPage.AbrirMultiplaAsync(opcoes.Prepend(new OpcaoFiltro { Codigo = "-1", Descricao = "(TODOS)" }), _codigos, AoTocar);

	/// <summary>O que estava marcado e nao aparece na lista atual continua valendo.</summary>
	private void AoTocar(OpcaoMarcavel tocada, IReadOnlyList<OpcaoMarcavel> opcoes)
	{
		if (tocada.Opcao.EhTodos)
			_codigos.Clear();
		else
			_codigos.Remove(tocada.Opcao.Codigo);

		_codigos.AddRange(opcoes.Where(o => o.Marcado && !o.Opcao.EhTodos && !_codigos.Contains(o.Opcao.Codigo)).Select(o => o.Opcao.Codigo).ToList());
		AtualizarTitulo();
	}

	private void AtualizarTitulo()
	{
		var detalhe = _codigos.Count > 0 ? $"({_codigos.Count})" : Traducao.Instancia["PedidoTela_Global_Todos"];
		Titulo = $"{Traducao.Instancia[_chaveTitulo]}\n{detalhe}";
	}
}

/// <summary>Um periodo do painel "+ Filtros".</summary>
public partial class FiltroPeriodo(string chaveTitulo, bool fimNoFinalDoDia) : ObservableObject
{
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TextoInicio))]
	private DateTime? inicio;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TextoFim))]
	private DateTime? fim;

	public string ChaveTitulo { get; } = chaveTitulo;

	public string TextoInicio => Texto(Inicio, "PedidoTela_TituloVC_BtnInicio");
	public string TextoFim => Texto(Fim, "PedidoTela_TituloVC_BtnFim");

	private static string Texto(DateTime? data, string chave) => data?.ToString("dd/MM/yyyy", FormatoCarrinho.PtBr) ?? Traducao.Instancia[chave];

	private static DateTime FinalDoDia(DateTime data) => data.Date.AddHours(23).AddMinutes(59);

	/// <summary>O fim nunca fica antes do inicio.</summary>
	public void DefinirInicio(DateTime data)
	{
		Inicio = data.Date;
		if (Fim < Inicio)
			Fim = fimNoFinalDoDia ? FinalDoDia(data) : data.Date;
	}

	public void DefinirFim(DateTime data) => Fim = FinalDoDia(data);

	public void Limpar() => Inicio = Fim = null;
}
