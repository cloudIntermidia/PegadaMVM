using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Contatos do cliente (FormCadastroContatoViewModel do PegadaMV). Aberto do cadastro do cliente (Acumular), salvar
/// acrescenta na lista dele, limpa os campos e continua na tela. Fora dele (EditarGravados), salvar grava e fecha.
/// </summary>
public partial class CadastroContatoViewModel : BaseViewModel
{
	private readonly CadastroClienteService _cadastroService;
	private readonly ContatoService _contatoService;
	private string? _codPessoaCliente;
	private ContatoCliente? _emEdicao;
	private Func<Task>? _aoGravar;
	private bool _avisarSucesso;
	private string? _telefoneGravado;
	private string? _telefoneExibido;

	/// <summary>Contatos novos do cadastro do cliente; null ao editar os gravados.</summary>
	private ObservableCollection<ContatoCliente>? _novos;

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

	public CadastroContatoViewModel(CadastroClienteService cadastroService, ContatoService contatoService)
	{
		_cadastroService = cadastroService;
		_contatoService = contatoService;
	}

	/// <summary>Enquanto nao ha contato novo, a lista mostra os ja gravados do cliente em edicao.</summary>
	public async Task AcumularAsync(ObservableCollection<ContatoCliente> novos, string? codPessoaCliente = null)
	{
		_novos = novos;
		_codPessoaCliente = codPessoaCliente;
		Contatos = novos.Count == 0 && codPessoaCliente is not null
			? new ObservableCollection<ContatoCliente>(await _contatoService.BuscarContatosAsync(codPessoaCliente))
			: novos;
	}

	/// <summary>Sem contato, inclui um novo.</summary>
	public void EditarGravados(string codPessoaCliente, IEnumerable<ContatoCliente> gravados, ContatoCliente? contato, Func<Task> aoGravar,
		bool avisarSucesso = false)
	{
		_avisarSucesso = avisarSucesso;
		_codPessoaCliente = codPessoaCliente;
		_emEdicao = contato;
		_aoGravar = aoGravar;
		Contatos = new ObservableCollection<ContatoCliente>(gravados);
		if (contato is null)
			return;

		Nome = contato.Nome ?? string.Empty;
		Email = contato.Email ?? string.Empty;
		if (contato.Telefone.Length > 2)
		{
			Ddd = contato.Telefone[..2];
			Telefone = SepararNumero(contato.Telefone);
		}

		_telefoneGravado = contato.Telefone;
		_telefoneExibido = Ddd + Telefone;
		if (contato.DataNascimento > DateTime.MinValue)
		{
			DataNascimento = contato.DataNascimento;
			ConfirmarDataNascimento();
		}

		Cargo = string.IsNullOrEmpty(contato.Cargo) ? null : new OpcaoFiltro { Descricao = contato.Cargo };
		CopiaBoleto = contato.CopiaBoleto;
		CopiaPedido = contato.CopiaPedido;
		AlertaPagamento = contato.AlertaPagamento;
		AlertaVencimento = contato.AlertaVencimento;
		RecebeMarketing = contato.RecebeMarketing;
	}

	/// <summary>O ERP grava o telefone com separadores variados: o numero sai pelo tamanho, e fora dos conhecidos fica em branco.</summary>
	private static string SepararNumero(string fone) => fone.Length switch
	{
		9 when fone.Replace(" ", "") is { Length: >= 8 } n => $"{n[..4]}-{n[4..8]}",
		10 => $"{fone[2..6]}-{fone[6..]}",
		11 => $"{fone[2..7]}-{fone[7..]}",
		12 => $"{fone[3..8]}-{fone[8..]}",
		13 => $"{fone[4..9]}-{fone[9..]}",
		_ => string.Empty,
	};

	/// <summary>O que nao foi alterado volta como estava: a separacao acima pode perder digitos.</summary>
	private string TelefoneParaGravar() => _telefoneGravado is not null && Ddd + Telefone == _telefoneExibido
		? _telefoneGravado
		: (Ddd + Telefone).Replace("-", "").Replace(" ", "");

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
	private Task SalvarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if ((Validar() ?? await ValidarEmailAsync()) is { } problema)
		{
			await Dialogo.AvisarAsync(problema);
			return;
		}

		var contato = new ContatoCliente
		{
			SeqContato = _emEdicao?.SeqContato ?? 0,
			Nome = Nome,
			Cargo = Cargo!.Descricao,
			Email = Email,
			DataNascimento = DataNascimento,
			Telefone = TelefoneParaGravar(),
			CopiaBoleto = CopiaBoleto,
			CopiaPedido = CopiaPedido,
			AlertaPagamento = AlertaPagamento,
			AlertaVencimento = AlertaVencimento,
			RecebeMarketing = RecebeMarketing,
		};

		if (_novos is not null)
		{
			_novos.Add(contato);
			if (Contatos != _novos)
				Contatos.Add(contato);
			Limpar();
			return;
		}

		await _contatoService.SalvarAsync(_codPessoaCliente!, contato);
		if (_avisarSucesso)
			await Dialogo.AvisarAsync(T("FormCadContatoMsgCadastroSucesso"));
		await Dialogo.FecharModalAsync();
		if (_aoGravar is not null)
			await _aoGravar();
	});

	/// <summary>Primeiro problema, na ordem do PegadaIOS; null se estiver tudo certo.</summary>
	private string? Validar() =>
		MensagemCampo.Obrigatorio(Cargo?.Descricao, T("FormCadContatoLblCargo"))
		?? MensagemCampo.Obrigatorio(Email, T("FormCadContatoLblEmail"))
		?? MensagemCampo.Obrigatorio(Telefone, T("FormCadClienteFieldTelefone"))
		?? MensagemCampo.Obrigatorio(Ddd, "DDD")
		?? MensagemCampo.Obrigatorio(Nome, T("FormCadContatoLblNome"))
		?? MensagemCampo.Tamanho(Nome, 79, T("FormCadContatoLblNome"))
		?? MensagemCampo.Tamanho(Telefone, 15, T("FormCadClienteFieldTelefone"))
		?? MensagemCampo.Tamanho(Email, 100, T("FormCadContatoLblEmail"));

	private async Task<string?> ValidarEmailAsync()
	{
		var duplicado = _novos?.Any(c => string.Equals(c.Email, Email, StringComparison.OrdinalIgnoreCase)) == true
			|| (_codPessoaCliente is not null && await _contatoService.EmailJaExisteAsync(_codPessoaCliente, Email, _emEdicao?.SeqContato ?? 0));
		return duplicado ? T("FormCadContatoMsgEmailDuplicado") : null;
	}

	private void Limpar()
	{
		Nome = Email = Ddd = Telefone = TextoDataNascimento = string.Empty;
		DataNascimento = DateTime.Today;
		CopiaBoleto = CopiaPedido = AlertaPagamento = AlertaVencimento = RecebeMarketing = true;
		Cargo = null;
	}
}
