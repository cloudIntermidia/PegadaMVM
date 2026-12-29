using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>Linha do encaixotamento: caixas iguais, com os pares de cada tamanho.</summary>
public partial class CaixaEncaixotamento(int quantidade, IReadOnlyList<GradeTamanho> grades) : ObservableObject
{
	public int Quantidade { get; } = quantidade;

	public IReadOnlyList<GradeTamanho> Grades { get; } = grades;

	public int Pares => Grades.Sum(g => g.Qtd);

	public void AvisarPares() => OnPropertyChanged(nameof(Pares));
}

/// <summary>
/// Divide a grade em caixas quando ela nao fecha um corrugado do modelo (EncaixotamentoViewController do PegadaIOS).
/// </summary>
public partial class EncaixotamentoViewModel : ObservableObject
{
	private readonly IReadOnlyList<int> _corrugados;
	private readonly Func<IReadOnlyList<ItemInclusao>, Task> _incluir;
	private bool _confirmado;

	[ObservableProperty]
	private int corrugado;

	[ObservableProperty]
	private PedidoOpcoes? opcoes;

	[ObservableProperty]
	private int totalCaixas;

	[ObservableProperty]
	private int totalPares;

	/// <summary>Pares de cada tamanho somados nas linhas.</summary>
	[ObservableProperty]
	private IReadOnlyList<int> totais = [];

	public EncaixotamentoViewModel(IReadOnlyList<GradeTamanho> grade, IReadOnlyList<int> corrugados, Func<IReadOnlyList<ItemInclusao>, Task> incluir)
	{
		Tamanhos = grade;
		_corrugados = corrugados;
		_incluir = incluir;
		Editor = new EditorGrade(AoAlterar);
		if (corrugados.Count > 0)
			Corrugado = corrugados[0];
	}

	public IReadOnlyList<GradeTamanho> Tamanhos { get; }

	public ObservableCollection<CaixaEncaixotamento> Caixas { get; } = [];

	public EditorGrade Editor { get; }

	partial void OnCorrugadoChanged(int value)
	{
		Editor.Selecionar(null);
		Caixas.Clear();
		foreach (var caixa in Encaixotador.Distribuir(Tamanhos.Select(t => t.Qtd), value, _corrugados))
			Caixas.Add(new CaixaEncaixotamento(caixa.Quantidade, Tamanhos.Select((t, i) => t.Copiar(caixa.Pares[i])).ToList()));
		Totalizar();
	}

	private void AoAlterar(GradeTamanho grade)
	{
		Caixas.FirstOrDefault(c => c.Grades.Contains(grade))?.AvisarPares();
		Totalizar();
	}

	private void Totalizar()
	{
		TotalCaixas = Caixas.Sum(c => c.Quantidade);
		TotalPares = Caixas.Sum(c => c.Pares);
		Totais = Tamanhos.Select((_, i) => Caixas.Sum(c => c.Grades[i].Qtd)).ToList();
	}

	[RelayCommand]
	private void EscolherCorrugado() => Opcoes = new PedidoOpcoes(
		_corrugados.Select(c => new OpcaoFiltro { Codigo = c.ToString(), Descricao = c.ToString() }).ToList(),
		opcao => Corrugado = int.Parse(opcao.Codigo));

	/// <summary>Repete a ultima linha.</summary>
	[RelayCommand]
	private void AdicionarCaixa()
	{
		if (Caixas.LastOrDefault() is not { } ultima)
			return;

		Caixas.Add(new CaixaEncaixotamento(ultima.Quantidade, ultima.Grades.Select(g => g.Copiar(g.Qtd)).ToList()));
		Totalizar();
	}

	[RelayCommand]
	private async Task RemoverCaixaAsync(CaixaEncaixotamento caixa)
	{
		var traducao = Traducao.Instancia;
		if (!await Dialogo.PerguntarAsync(traducao["EncaixotamentoMsgRemoverCaixa"], traducao["GlobalTituloAtencao"],
				traducao["CarrinhoPageVMMessageSim"], traducao["CarrinhoPageVMMessageNao"]))
			return;

		if (caixa.Grades.Any(g => g.Selecionado))
			Editor.Selecionar(null);
		Caixas.Remove(caixa);
		Totalizar();
	}

	[RelayCommand]
	private static Task VoltarAsync() => Dialogo.FecharModalAsync();

	[RelayCommand]
	private async Task IncluirAsync()
	{
		if (_confirmado)
			return;

		if (Caixas.Count == 0 || Caixas.Any(c => !_corrugados.Contains(c.Pares)))
		{
			await Dialogo.AvisarAsync("Caixa inválida!", Traducao.Instancia["DetalheTituloErro"]);
			return;
		}

		_confirmado = true;

		// Fecha antes de incluir: o aviso de item incluido sumiria junto com a tela.
		await Dialogo.FecharModalAsync();
		await _incluir(Caixas.Select(c => new ItemInclusao(Math.Max(1, c.Quantidade), c.Grades)).ToList());
	}
}
