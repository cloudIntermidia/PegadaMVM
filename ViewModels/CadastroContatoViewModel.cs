using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Contatos de um cliente ainda nao gravado (FormCadastroContatoViewModel do PegadaMV): salvar acrescenta na lista
/// do cadastro, limpa os campos e continua na tela.
/// </summary>
public partial class CadastroContatoViewModel : BaseViewModel
{
	private readonly CadastroClienteService _cadastroService;

	[ObservableProperty] private ObservableCollection<ContatoCliente> contatos = [];
	[ObservableProperty] private PedidoOpcoes? pedidoOpcoes;

	[ObservableProperty] private string nome = string.Empty;
	[ObservableProperty] private string email = string.Empty;
	[ObservableProperty] private string ddd = string.Empty;
	[ObservableProperty] private string telefone = string.Empty;

	/// <summary>Vale hoje se o seletor nao for usado; o campo so mostra a data depois do OK dele.</summary>
	[ObservableProperty] private DateTime dataNascimento = DateTime.Today;
	[ObservableProperty] private string textoDataNascimento = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TextoCargo))]
	[NotifyPropertyChangedFor(nameof(TemCargo))]
	private OpcaoFiltro? cargo;

	[ObservableProperty] private bool copiaBoleto = true;
	[ObservableProperty] private bool copiaPedido = true;
	[ObservableProperty] private bool alertaPagamento = true;
	[ObservableProperty] private bool alertaVencimento = true;
	[ObservableProperty] private bool recebeMarketing = true;

	public CadastroContatoViewModel(CadastroClienteService cadastroService)
	{
		_cadastroService = cadastroService;
	}

	public bool TemCargo => Cargo is not null;
	public string TextoCargo => Cargo?.Descricao ?? T("FormCadContatoLblCargo");

	private static string T(string chave) => Traducao.Instancia[chave];

	public void ConfirmarDataNascimento() => TextoDataNascimento = DataNascimento.ToString("dd/MM/yyyy");

	[RelayCommand]
	private Task SelecionarCargoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var cargos = await _cadastroService.BuscarCargosAsync();
		if (cargos.Count == 0)
			await Dialogo.AvisarAsync(T("FormCadContatoMsgNenhumCargo"));
		else
			PedidoOpcoes = new PedidoOpcoes(cargos, o => Cargo = o);
	});

	[RelayCommand]
	private static Task FecharAsync() => Dialogo.FecharModalAsync();

	[RelayCommand]
	private async Task SalvarAsync()
	{
		if (Validar() is { } problema)
		{
			await Dialogo.AvisarAsync(problema);
			return;
		}

		Contatos.Add(new ContatoCliente
		{
			Nome = Nome,
			Cargo = Cargo!.Descricao,
			Email = Email,
			DataNascimento = DataNascimento,
			Telefone = Ddd + Telefone,
			CopiaBoleto = CopiaBoleto,
			CopiaPedido = CopiaPedido,
			AlertaPagamento = AlertaPagamento,
			AlertaVencimento = AlertaVencimento,
			RecebeMarketing = RecebeMarketing,
		});
		Limpar();
	}

	/// <summary>Primeiro problema, na ordem do PegadaIOS; null se estiver tudo certo.</summary>
	private string? Validar() =>
		MensagemCampo.Obrigatorio(Cargo?.Descricao, T("FormCadContatoLblCargo"))
		?? MensagemCampo.Obrigatorio(Email, T("FormCadContatoLblEmail"))
		?? MensagemCampo.Obrigatorio(Telefone, T("FormCadClienteFieldTelefone"))
		?? MensagemCampo.Obrigatorio(Ddd, "DDD")
		?? MensagemCampo.Obrigatorio(Nome, T("FormCadContatoLblNome"))
		?? MensagemCampo.Tamanho(Nome, 79, T("FormCadContatoLblNome"))
		?? MensagemCampo.Tamanho(Telefone, 15, T("FormCadClienteFieldTelefone"))
		?? MensagemCampo.Tamanho(Email, 100, T("FormCadContatoLblEmail"))
		?? (Contatos.Any(c => string.Equals(c.Email, Email, StringComparison.OrdinalIgnoreCase)) ? T("FormCadContatoMsgEmailDuplicado") : null);

	private void Limpar()
	{
		Nome = Email = Ddd = Telefone = TextoDataNascimento = string.Empty;
		DataNascimento = DateTime.Today;
		CopiaBoleto = CopiaPedido = AlertaPagamento = AlertaVencimento = RecebeMarketing = true;
		Cargo = null;
	}
}
