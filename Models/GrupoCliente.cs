using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Um grupo (rede) de clientes, do segmento "Grupo" do Novo Atendimento.</summary>
public partial class GrupoCliente : ObservableObject
{
	public string CodGrupoCliente { get; set; } = string.Empty;

	public string Descricao { get; set; } = string.Empty;

	public int QtdClientes { get; set; }

	public int QtdBloqueados { get; set; }

	public bool PossuiBloqueados => QtdBloqueados > 0;

	public string Titulo => PossuiBloqueados
		? $"{Descricao} - {CodGrupoCliente} - {QtdClientes} cliente(s)  - {QtdBloqueados} bloqueado(s) "
		: $"{Descricao} - {CodGrupoCliente} - {QtdClientes} cliente(s) ";

	[ObservableProperty]
	private bool selecionado;

	[ObservableProperty]
	private bool marcado;
}
