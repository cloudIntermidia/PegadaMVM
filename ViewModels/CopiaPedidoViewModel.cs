using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>Copia de pedido (CopiaCarrinhoViewController do PegadaIOS): escolhe o cliente que recebe o carrinho.</summary>
public partial class CopiaPedidoViewModel(ClienteService clienteService, CarrinhoTelaService carrinhoTelaService, SessaoService sessaoService,
	Carrinho carrinho, Func<Task> aoCopiar) : ObservableObject
{
	private IReadOnlyList<Cliente> _todos = [];

	[ObservableProperty]
	private IReadOnlyList<Cliente> clientes = [];

	[ObservableProperty]
	private string pesquisa = string.Empty;

	[ObservableProperty]
	private Cliente? selecionado;

	public IndicadorEspera Espera { get; } = new();

	private static string T(string chave) => Traducao.Instancia[chave];

	[RelayCommand]
	private Task CarregarAsync() => Dialogo.ProtegerAsync(() => Espera.ExecutarAsync(T("NovoAtendMsgCarregandoClientes"), async () =>
	{
		if (sessaoService.UsuarioLogado is not { } usuario)
			return;

		_todos = await clienteService.BuscarClientesAsync(usuario, null, null, null, null, null);
		Pesquisar();
	}));

	/// <summary>Razao social, nome fantasia, codigo ou CNPJ, com ou sem pontuacao.</summary>
	[RelayCommand]
	private void Pesquisar()
	{
		var texto = Pesquisa.Trim();
		var cnpj = CnpjHelper.Limpar(texto);
		Selecionar(null);
		Clientes = texto.Length == 0
			? _todos
			: _todos.Where(c => Contem(c.RazaoSocial, texto) || Contem(c.NomeFantasia, texto) || Contem(c.CodPessoaCliente, texto)
				|| (cnpj.Length > 0 && Contem(CnpjHelper.Limpar(c.CNPJ), cnpj))).ToList();
	}

	private static bool Contem(string? valor, string texto) => valor?.Contains(texto, StringComparison.CurrentCultureIgnoreCase) == true;

	[RelayCommand]
	private void Selecionar(Cliente? cliente)
	{
		if (Selecionado is { } anterior)
			anterior.Selecionado = false;
		Selecionado = cliente;
		if (cliente is not null)
			cliente.Selecionado = true;
	}

	[RelayCommand]
	private static Task CancelarAsync() => Dialogo.FecharModalAsync();

	[RelayCommand]
	private async Task SalvarAsync()
	{
		var titulo = T("GlobalTituloAtencao");
		if (Selecionado is not { } cliente)
		{
			await Dialogo.AvisarAsync(T("CopiarMsgSelecioneCliente"), titulo);
			return;
		}

		if (!cliente.Liberado)
		{
			await Dialogo.AvisarAsync(T("CopiarMsgClienteBloqueado"), titulo);
			return;
		}

		if (carrinho.CodSituacaoPedido == SituacaoCarrinho.Cancelado)
		{
			await Dialogo.AvisarAsync(T("CopiarMsgPedidoCancelado"), titulo);
			return;
		}

		try
		{
			var novo = string.Empty;
			await Espera.ExecutarAsync(T("CopiarMsgCopiando"), async () =>
				novo = await carrinhoTelaService.CopiarAsync(carrinho, cliente, sessaoService.AtendimentoAtual?.CodAtendimento, sessaoService.UsuarioLogado!));
			await Dialogo.AvisarAsync($"{T("CopiarMsgSucesso")} {novo}");
		}
		catch (Exception ex)
		{
			await Dialogo.AvisarAsync($"{T("CopiarMsgErro")} {ex.Message}");
			return;
		}

		await Dialogo.FecharModalAsync();
		await aoCopiar();
	}
}
