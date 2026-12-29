using CommunityToolkit.Mvvm.ComponentModel;
using PegadaMVM.Idiomas;

namespace PegadaMVM.Models;

/// <summary>Um check do painel de filtros do Catalogo.</summary>
public partial class OpcaoCatalogo(string chaveTitulo) : ObservableObject
{
	public string Titulo { get; } = Traducao.Instancia[chaveTitulo];

	[ObservableProperty]
	private bool marcado;
}
