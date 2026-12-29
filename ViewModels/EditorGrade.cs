using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Models;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Digitacao de quantidades por toque (tapAddGrade do PegadaIOS): cada toque soma 1. Com o teclado aberto, o toque so
/// escolhe onde digitar. Quantidade com Maximo nao passa dele.
/// </summary>
public partial class EditorGrade(Action<GradeTamanho> aoAlterar) : ObservableObject
{
	private GradeTamanho? _selecionada;
	private bool _substituir;

	/// <summary>Pronta Entrega: o toque soma mesmo com o teclado aberto e o digito continua o numero que ja esta la.</summary>
	public bool SomaComTeclado { get; init; }

	/// <summary>Chamado quando a quantidade pedida passa do Maximo; ela fica como estava.</summary>
	public Action<GradeTamanho>? AoPassarMaximo { get; init; }

	[ObservableProperty]
	private bool tecladoVisivel;

	[RelayCommand]
	private void AlternarTeclado()
	{
		TecladoVisivel = !TecladoVisivel;
		_substituir = TecladoVisivel && !SomaComTeclado;
	}

	[RelayCommand]
	private void Tocar(GradeTamanho grade)
	{
		Selecionar(grade);
		_substituir = !SomaComTeclado;
		if (TecladoVisivel && !SomaComTeclado)
			return;

		Alterar(grade, grade.Qtd + 1);
	}

	[RelayCommand]
	private void Zerar(GradeTamanho grade)
	{
		Selecionar(grade);
		grade.Qtd = grade.Minimo;
		aoAlterar(grade);
	}

	[RelayCommand]
	private void Digitar(string digito)
	{
		if (_selecionada is not { } grade)
			return;

		var quantidade = GradeTamanho.Digitar(grade.Qtd, digito, _substituir);
		_substituir = false;
		Alterar(grade, quantidade);
	}

	private void Alterar(GradeTamanho grade, int quantidade)
	{
		if (quantidade > grade.Maximo)
		{
			AoPassarMaximo?.Invoke(grade);
			return;
		}

		grade.Qtd = quantidade;
		aoAlterar(grade);
	}

	[RelayCommand]
	private void Limpar()
	{
		if (_selecionada is { } grade)
			Zerar(grade);
	}

	public void Selecionar(GradeTamanho? grade)
	{
		if (_selecionada is not null)
			_selecionada.Selecionado = false;

		_selecionada = grade;
		if (grade is not null)
			grade.Selecionado = true;
	}
}
