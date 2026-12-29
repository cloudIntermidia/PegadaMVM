using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>Clientes do atendimento de grupo que recebem o item (GrupoClienteViewController do PegadaIOS).</summary>
public partial class PainelGrupoViewModel(CarrinhoService carrinhoService) : ObservableObject
{
	private string _codAtendimento = string.Empty;

	[ObservableProperty]
	private bool visivel;

	[ObservableProperty]
	private string titulo = string.Empty;

	[ObservableProperty]
	private bool todosMarcados;

	[ObservableProperty]
	private IReadOnlyList<ClienteGrupoAtendimento> clientes = [];

	/// <summary>Quem recebe o item: marcado e sem bloqueio de venda.</summary>
	public IReadOnlyList<ClienteGrupoAtendimento> Selecionados => Clientes.Where(c => c.Marcado && c.PermitePedido).ToList();

	public async Task CarregarAsync(Atendimento? atendimento)
	{
		if (atendimento is not { EhGrupo: true })
			return;

		_codAtendimento = atendimento.CodAtendimento;
		Clientes = await carrinhoService.BuscarClientesGrupoAsync(_codAtendimento);
		var grupo = Clientes.FirstOrDefault(c => !string.IsNullOrEmpty(c.DescricaoGrupo))?.DescricaoGrupo ?? atendimento.Descricao;
		Titulo = $"{Traducao.Instancia["DetalheLblGrupoCliente"]} {grupo}";
		AtualizarTodos();
		Visivel = true;
	}

	private void AtualizarTodos() => TodosMarcados = Clientes.Count > 0 && Clientes.All(c => c.Marcado);

	[RelayCommand]
	private Task MarcarAsync(ClienteGrupoAtendimento cliente) => Dialogo.ProtegerAsync(async () =>
	{
		if (!cliente.PermitePedido)
			return;

		cliente.Marcado = !cliente.Marcado;
		AtualizarTodos();
		await carrinhoService.MarcarClienteGrupoAsync(_codAtendimento, cliente.Marcado, cliente.CodPessoaCliente);
	});

	[RelayCommand]
	private Task MarcarTodosAsync() => Dialogo.ProtegerAsync(async () =>
	{
		TodosMarcados = !TodosMarcados;
		foreach (var cliente in Clientes)
			cliente.Marcado = TodosMarcados;

		await carrinhoService.MarcarClienteGrupoAsync(_codAtendimento, TodosMarcados);
	});
}
