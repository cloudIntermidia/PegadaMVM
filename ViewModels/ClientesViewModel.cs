using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Negocio > Clientes (CadastroClientePage do PegadaMV).</summary>
public partial class ClientesViewModel(SessaoService sessaoService, CadastroClienteService cadastroService, ContatoService contatoService,
	ClienteService clienteService, PedidoService pedidoService, TransmissaoClienteService transmissaoService, IServiceProvider serviceProvider) : ObservableObject
{
	/// <summary>Em branco ate escolher um cliente.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TextoCliente))]
	private FichaCliente ficha = new();

	[ObservableProperty] private IReadOnlyList<ContatoCliente> contatos = [];
	[ObservableProperty] private IReadOnlyList<ContatoCliente> contatosGrupo = [];

	/// <summary>Editar e transmitir so aparecem com o parametro MANTEMCADASTRO liberado.</summary>
	[ObservableProperty] private bool mantemCadastro;

	public IndicadorEspera Espera { get; } = new();

	private bool TemCliente => Ficha.CodPessoaCliente.Length > 0;

	public string TextoCliente => TemCliente ? $"{T("PegCadClienteBtnSelecionarCliente")}\n{Ficha.RazaoSocial}" : T("PegCadClienteBtnSelecionarCliente").Trim();

	private Usuario Usuario => sessaoService.UsuarioLogado ?? throw new InvalidOperationException("Nenhum usuario logado.");

	private static string T(string chave) => Traducao.Instancia[chave];

	[RelayCommand]
	private Task IniciarAsync() => Dialogo.ProtegerAsync(async () => MantemCadastro = await cadastroService.MantemCadastroAsync());

	[RelayCommand]
	private Task AbrirClienteAsync() => Dialogo.ProtegerAsync(() => Dialogo.AbrirModalAsync(new SelecaoClientePage(
		new SelecaoClienteViewModel(clienteService, pedidoService, serviceProvider, Usuario, async escolhido =>
		{
			if (escolhido is not null)
				await Dialogo.ProtegerAsync(() => CarregarAsync(escolhido.CodPessoaCliente));
		}, limparSoFiltros: true))));

	private async Task CarregarAsync(string codPessoaCliente)
	{
		if (await cadastroService.BuscarFichaAsync(codPessoaCliente, Usuario) is not { } lida)
			return;

		// Sem grupo, "Contatos Grupo" repete os do proprio cliente.
		var doCliente = await contatoService.BuscarContatosAsync(codPessoaCliente);
		var doGrupo = string.IsNullOrEmpty(lida.CodGrupoCliente) ? doCliente : await contatoService.BuscarContatosDoGrupoAsync(lida.CodGrupoCliente);

		Ficha = lida;
		Contatos = doCliente;
		ContatosGrupo = doGrupo;
	}

	private Task RecarregarAsync() => TemCliente ? Dialogo.ProtegerAsync(() => CarregarAsync(Ficha.CodPessoaCliente)) : Task.CompletedTask;

	/// <summary>Verdadeiro se avisou que falta escolher o cliente.</summary>
	private async Task<bool> AvisarSemClienteAsync()
	{
		if (TemCliente)
			return false;

		await Dialogo.AvisarAsync(T("PegCadClienteMsgSelecioneClientePrimeiro"));
		return true;
	}

	/// <summary>Abre com os dados lidos na hora; um cliente fora da carteira nao abre, como no PegadaMV.</summary>
	[RelayCommand]
	private Task EditarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (await AvisarSemClienteAsync())
			return;
		if (await cadastroService.BuscarFichaAsync(Ficha.CodPessoaCliente, Usuario) is not { NaCarteira: true } atual)
			return;

		var pagina = serviceProvider.GetRequiredService<CadastroClienteNovoPage>();
		pagina.ViewModel.Fechada += RecarregarAsync;
		await pagina.ViewModel.EditarAsync(atual);
		await Dialogo.AbrirModalAsync(pagina);
	});

	/// <summary>Envia todos os cadastros em digitacao do aparelho, e nao so o do cliente da tela.</summary>
	[RelayCommand]
	private Task TransmitirAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (!await Dialogo.PerguntarAsync(T("PegCadClienteMsgConfirmTransmitir"), T("PegCadClienteBtnConfirmTransmitirTitulo"), T("PegCadClienteBtnSim"), T("PegCadClienteBtnNao")))
			return;

		await transmissaoService.PrepararAsync(Usuario);
		var pendentes = await transmissaoService.BuscarPendentesAsync();
		if (pendentes.Count == 0)
		{
			await Dialogo.AvisarAsync(T("PegCadClienteMsgNenhumCadastro"), T("GlobalTituloAtencao"));
			return;
		}

		try
		{
			var mensagem = string.Empty;
			await Espera.ExecutarAsync(T("GlobalMsgTransmitindoCadastros"), async () => mensagem = await transmissaoService.TransmitirAsync(pendentes));
			await Dialogo.AvisarAsync(mensagem, T("PegCadClienteTransClienteTitulo"));
		}
		catch (TransmissaoClienteException ex)
		{
			await Dialogo.AvisarAsync($"{ex.Message}.", T("PegCadClienteErro"));
		}

		await RecarregarAsync();
	});

	// ------------------------------------------------------------------ Contatos

	[RelayCommand]
	private Task NovoContatoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (!await AvisarSemClienteAsync())
			await AbrirContatoAsync(Ficha.CodPessoaCliente, null);
	});

	/// <summary>Em "Contatos Grupo" o contato pode ser de outro cliente da rede.</summary>
	[RelayCommand]
	private Task EditarContatoAsync(ContatoCliente contato) => Dialogo.ProtegerAsync(() => AbrirContatoAsync(contato.CodPessoaCliente, contato));

	private Task AbrirContatoAsync(string codPessoaCliente, ContatoCliente? contato)
	{
		var pagina = serviceProvider.GetRequiredService<ContatoPopupPage>();
		pagina.ViewModel.EditarGravados(codPessoaCliente, [], contato, RecarregarAsync, avisarSucesso: true);
		return Dialogo.AbrirModalAsync(pagina);
	}

	[RelayCommand]
	private Task InativarContatoAsync(ContatoCliente contato) => Dialogo.ProtegerAsync(async () =>
	{
		if (!await Dialogo.PerguntarAsync(T("PegCadClienteMsgInativarContato"), T("GlobalTituloAtencao"), T("PegCadClienteBtnSim"), T("PegCadClienteBtnNao")))
			return;

		await contatoService.InativarAsync(contato);
		await RecarregarAsync();
	});
}
