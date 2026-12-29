using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Botao de um nivel, na barra (posicoes 1 a 6) ou no painel de filtros (7 a 12).</summary>
public partial class NivelBotao : ObservableObject
{
	/// <summary>Nome do nivel e, na segunda linha, o que esta selecionado.</summary>
	[ObservableProperty]
	private string titulo = string.Empty;

	[ObservableProperty]
	private bool visivel;
}
