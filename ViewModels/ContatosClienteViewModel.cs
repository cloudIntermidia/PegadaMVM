using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Contatos e e-mail do cliente, abertos do Fechamento (ContatoViewController do PegadaIOS).</summary>
public partial class ContatosClienteViewModel(ContatoService contatoService, IServiceProvider serviceProvider, string codPessoaCliente, string razaoSocial,
	Func<Task> aoVoltar) : ObservableObject
{
	[ObservableProperty]
	private IReadOnlyList<ContatoCliente> contatos = [];

	[ObservableProperty]
	private ContatoCliente? selecionado;

	[ObservableProperty]
	private string? email;

	/// <summary>Nenhum e-mail gravado: mostra "*Preencha o campo E-mail.".</summary>
	[ObservableProperty]
	private bool emailPendente;

	private static string T(string chave) => Traducao.Instancia[chave];

	[RelayCommand]
	private Task CarregarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		Selecionado = null;
		Contatos = await contatoService.BuscarContatosAsync(codPessoaCliente);
		Email = await contatoService.BuscarEmailAsync(codPessoaCliente);
		EmailPendente = Email is null;

		if (Contatos.Count == 0)
			await Dialogo.AvisarAsync(string.Format(T("ContatoClienteMsgCadastreContato"), razaoSocial), T("GlobalTituloAtencao"));
		else if (Contatos.All(c => c.TelefonePendente))
			await Dialogo.AvisarAsync(T("ContatoClienteMsgCadastreTelefone"), T("GlobalTituloAtencao"));
	});

	[RelayCommand]
	private async Task VoltarAsync()
	{
		await Dialogo.FecharModalAsync();
		await aoVoltar();
	}

	[RelayCommand]
	private async Task SalvarEmailAsync()
	{
		if (string.IsNullOrWhiteSpace(Email))
		{
			await Dialogo.AvisarAsync(T("ContatoClienteMsgDigiteEmail"), T("GlobalTituloAtencao"));
			return;
		}

		try
		{
			await contatoService.SalvarEmailAsync(codPessoaCliente, Email.Trim());
		}
		catch (Exception ex)
		{
			LogTransmissao.RegistrarErro("Contatos: e-mail do cliente", ex);
			await Dialogo.AvisarAsync(T("ContatoClienteMsgErroSalvarEmail"), T("GlobalTituloAtencao"));
			return;
		}

		EmailPendente = false;
		await Dialogo.AvisarAsync(T("ContatoClienteMsgEmailSalvo"), T("ContatoClienteTituloSucesso"));
	}

	[RelayCommand]
	private Task AdicionarAsync() => AbrirCadastroAsync(null);

	[RelayCommand]
	private Task EditarAsync() => Selecionado is { } contato
		? AbrirCadastroAsync(contato)
		: Dialogo.AvisarAsync(T("ContatoClienteMsgSelecioneContato"), T("GlobalTituloAtencao"));

	private async Task AbrirCadastroAsync(ContatoCliente? contato)
	{
		var pagina = serviceProvider.GetRequiredService<CadastroContatoPage>();
		pagina.ViewModel.EditarGravados(codPessoaCliente, Contatos, contato, CarregarAsync);
		await Dialogo.AbrirModalAsync(pagina);
	}
}
