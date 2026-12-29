using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Aviso de "aguarde" de uma tela; mostrado pelo EsperaView.</summary>
public partial class IndicadorEspera : ObservableObject
{
	[ObservableProperty]
	private bool visivel;

	[ObservableProperty]
	private string mensagem = string.Empty;

	public async Task ExecutarAsync(string mensagem, Func<Task> acao)
	{
		Mensagem = mensagem;
		Visivel = true;
		try
		{
			await acao();
		}
		finally
		{
			Visivel = false;
		}
	}
}
