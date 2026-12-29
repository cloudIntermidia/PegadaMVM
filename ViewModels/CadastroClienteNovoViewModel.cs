using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>
/// Cadastro de cliente novo (FormCadastroClienteViewModel do PegadaMV, CadastroClienteViewController do PegadaIOS).
/// O cliente fica em digitacao no aparelho ate ser transmitido.
/// </summary>
public partial class CadastroClienteNovoViewModel : BaseViewModel
{
	private const string Isento = "ISENTO";
	private const string TipoPessoaPreposto = "3";

	private static readonly IReadOnlyList<OpcaoFiltro> TiposChavePix =
		new[] { "Telefone", "E-mail", "CPF", "CNPJ", "Chave Aleatória", "Dados Bancários" }
			.Select(t => new OpcaoFiltro { Codigo = t, Descricao = t }).ToList();

	private readonly CadastroClienteService _cadastroService;
	private readonly SessaoService _sessaoService;
	private readonly IServiceProvider _serviceProvider;

	private List<OpcaoFiltro> _representantes = [];
	private List<OpcaoFiltro> _grupos = [];
	private List<OpcaoFiltro> _classesRisco = [];
	private string? _descricaoUf;

	/// <summary>A tela saiu, com ou sem cliente gravado.</summary>
	public event Func<Task>? Fechada;

	public CadastroCliente Cliente { get; } = new();

	/// <summary>Ficam em memoria ate o cliente ser gravado.</summary>
	public ObservableCollection<ContatoCliente> Contatos { get; } = [];

	[ObservableProperty] private PedidoOpcoes? pedidoOpcoes;

	[ObservableProperty] private OpcaoFiltro? representante;
	[ObservableProperty] private OpcaoFiltro? grupo;
	[ObservableProperty] private OpcaoFiltro? condicaoPagamento;
	[ObservableProperty] private OpcaoFiltro? classeRisco;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(InscricaoEstadualHabilitada))]
	private bool isentoSelecionado;

	/// <summary>O texto inicial e fixo no PegadaIOS; so muda depois de escolher um pais.</summary>
	[ObservableProperty] private string textoPais = "PAÍS\nBRASIL";

	[ObservableProperty] private string? cnpjCobranca;
	[ObservableProperty] private string? razaoSocialCobranca;

	// O PegadaMV tambem nao grava os dois campos do endereco de entrega.
	[ObservableProperty] private string? cnpjEntrega;
	[ObservableProperty] private string? razaoSocialEntrega;

	public CadastroClienteNovoViewModel(CadastroClienteService cadastroService, SessaoService sessaoService, IServiceProvider serviceProvider)
	{
		_cadastroService = cadastroService;
		_sessaoService = sessaoService;
		_serviceProvider = serviceProvider;
		Contatos.CollectionChanged += (_, _) =>
		{
			OnPropertyChanged(nameof(TemContatos));
			OnPropertyChanged(nameof(TextoContatos));
		};
	}

	public bool InscricaoEstadualHabilitada => !IsentoSelecionado;
	public bool TemContatos => Contatos.Count > 0;
	public string TextoContatos => string.Format(T("FormCadClienteMsgContatosAdicionados"), Contatos.Count);
	public string TextoUf => $"{T("FormCadClienteBtnUF")}\n{(string.IsNullOrEmpty(_descricaoUf) ? Cliente.Uf : _descricaoUf)}";
	public string TextoCidade => $"{T("FormCadClienteBtnCidade")}\n{Cliente.Cidade}";
	public string TextoValidadeSuframa => Cliente.DataValidadeSuframa?.ToString("dd/MM/yyyy") ?? string.Empty;

	/// <summary>O DatePicker nao aceita vazio: abre em hoje, mas so grava o que for escolhido.</summary>
	public DateTime DataValidadeSuframa
	{
		get => Cliente.DataValidadeSuframa ?? DateTime.Today;
		set
		{
			if (value == DataValidadeSuframa)
				return;

			Cliente.DataValidadeSuframa = value;
			OnPropertyChanged();
			OnPropertyChanged(nameof(TextoValidadeSuframa));
		}
	}

	private Usuario Usuario => _sessaoService.UsuarioLogado ?? throw new InvalidOperationException("Nenhum usuario logado.");

	private bool PaisBrasil => Cliente.CodPais == CadastroClienteService.CodPaisBrasil;

	private static string T(string chave) => Traducao.Instancia[chave];

	[RelayCommand]
	private Task CarregarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		_representantes = await _cadastroService.BuscarRepresentantesAsync(Usuario);
		_classesRisco = await _cadastroService.BuscarClassesRiscoAsync();
		_grupos = await _cadastroService.BuscarGruposAsync(Usuario);
		Representante ??= _representantes.FirstOrDefault();
		ClasseRisco ??= _classesRisco.FirstOrDefault();
	});

	// ------------------------------------------------------------------ Combos

	private async Task EscolherAsync(IReadOnlyList<OpcaoFiltro> opcoes, string? mensagemVazia, Action<OpcaoFiltro> aoEscolher)
	{
		if (opcoes.Count > 0)
			PedidoOpcoes = new PedidoOpcoes(opcoes, aoEscolher);
		else if (mensagemVazia is not null)
			await Dialogo.AvisarAsync(T(mensagemVazia));
	}

	[RelayCommand]
	private Task SelecionarRepresentanteAsync() => EscolherAsync(_representantes, "FormCadClienteMsgNenhumRepresentante", o => Representante = o);

	[RelayCommand]
	private Task SelecionarGrupoAsync() => EscolherAsync(_grupos, "FormCadClienteMsgNenhumGrupo", o => Grupo = o);

	[RelayCommand]
	private Task SelecionarClasseRiscoAsync() => EscolherAsync(_classesRisco, "FormCadClienteMsgNenhumaClasseRisco", o => ClasseRisco = o);

	[RelayCommand]
	private Task SelecionarTipoChavePixAsync() => EscolherAsync(TiposChavePix, null, o => Cliente.TipoChavePix = o.Descricao);

	[RelayCommand]
	private Task SelecionarCondicaoPagamentoAsync() => Dialogo.ProtegerAsync(async () =>
		await EscolherAsync(await _cadastroService.BuscarCondicoesPagamentoAsync(Usuario), "FormCadClienteMsgNenhumaCondPgto", o => CondicaoPagamento = o));

	/// <summary>Trocar de pais limpa UF e cidade, para nao gravar as de um pais no endereco de outro.</summary>
	[RelayCommand]
	private Task SelecionarPaisAsync() => Dialogo.ProtegerAsync(async () =>
		await EscolherAsync(await _cadastroService.BuscarPaisesAsync(), null, pais =>
		{
			TextoPais = $"{T("FormCadClienteLblPais")}\n{pais.Descricao}";
			if (pais.Codigo == Cliente.CodPais)
				return;

			Cliente.CodPais = pais.Codigo;
			DefinirUf(null, null);
		}));

	[RelayCommand]
	private Task SelecionarUfAsync() => Dialogo.ProtegerAsync(async () =>
		await EscolherAsync(await _cadastroService.BuscarUfsAsync(Cliente.CodPais), null, uf => DefinirUf(uf.Codigo, uf.Descricao)));

	private void DefinirUf(string? sigla, string? descricao)
	{
		Cliente.Uf = sigla;
		_descricaoUf = descricao;
		Cliente.Cidade = null;
		OnPropertyChanged(nameof(TextoUf));
		OnPropertyChanged(nameof(TextoCidade));
	}

	[RelayCommand]
	private Task SelecionarCidadeAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (string.IsNullOrEmpty(Cliente.Uf))
		{
			await Dialogo.AvisarAsync(T("FormCadClienteMsgSelecioneEstadoPrimeiro"));
			return;
		}

		var uf = PaisBrasil ? Cliente.Uf : _descricaoUf ?? Cliente.Uf;
		await EscolherAsync(await _cadastroService.BuscarMunicipiosAsync(uf, Cliente.CodPais), null, cidade =>
		{
			Cliente.Cidade = cidade.Descricao;
			OnPropertyChanged(nameof(TextoCidade));
		});
	});

	// ------------------------------------------------------------------ Checks e endereco de cobranca

	[RelayCommand]
	private void AlternarIsento()
	{
		IsentoSelecionado = !IsentoSelecionado;
		Cliente.InscricaoEstadual = IsentoSelecionado ? Isento : string.Empty;
	}

	[RelayCommand]
	private void AlternarContaOrdem() => Cliente.FaturaContaOrdem = !Cliente.FaturaContaOrdem;

	[RelayCommand]
	private void AlternarFaturamentoParcial() => Cliente.AceitaFaturamentoParcial = !Cliente.AceitaFaturamentoParcial;

	[RelayCommand]
	private void AlternarFaturamentoAntecipado() => Cliente.AceitaFaturamentoAntecipado = !Cliente.AceitaFaturamentoAntecipado;

	partial void OnCnpjCobrancaChanged(string? value) => _ = Dialogo.ProtegerAsync(BuscarClienteCobrancaAsync);

	/// <summary>O CNPJ de um cliente ja cadastrado preenche a razao social de cobranca.</summary>
	private async Task BuscarClienteCobrancaAsync()
	{
		var cnpj = CnpjHelper.Limpar(CnpjCobranca);
		if (cnpj.Length != 14)
		{
			// So apaga o que veio da busca; o que foi digitado a mao fica.
			if (Cliente.CodClienteCobranca is not null)
			{
				Cliente.CodClienteCobranca = null;
				RazaoSocialCobranca = null;
			}

			return;
		}

		var encontrado = await _cadastroService.BuscarPorCnpjAsync(cnpj);

		// O CNPJ pode ter mudado durante a consulta.
		if (cnpj != CnpjHelper.Limpar(CnpjCobranca))
			return;

		Cliente.CodClienteCobranca = encontrado?.Codigo;
		RazaoSocialCobranca = encontrado?.Descricao;
	}

	// ------------------------------------------------------------------ Contato, salvar e cancelar

	[RelayCommand]
	private Task CadastrarContatoAsync() => Dialogo.ProtegerAsync(async () =>
	{
		var pagina = _serviceProvider.GetRequiredService<Views.CadastroContatoPage>();
		pagina.ViewModel.Contatos = Contatos;
		await Dialogo.AbrirModalAsync(pagina);
	});

	[RelayCommand]
	private async Task FecharAsync()
	{
		await Dialogo.FecharModalAsync();
		if (Fechada is { } fechada)
			await fechada();
	}

	[RelayCommand]
	private Task SalvarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Usuario.CodTipoPessoa == TipoPessoaPreposto && string.IsNullOrEmpty(Usuario.CodRepresentantePreposto))
		{
			await Dialogo.AvisarAsync(T("FormCadClienteMsgErroRelacaoPrepostoRepresentante"), T("FormCadClienteTituloErroRelacao"));
			return;
		}

		Cliente.NomeFantasia = SemAspas(Cliente.NomeFantasia);
		Cliente.RazaoSocial = SemAspas(Cliente.RazaoSocial);

		if (await ValidarAsync() is { } problema)
		{
			await Dialogo.AvisarAsync(problema);
			return;
		}

		Cliente.CodPessoaVendedor = Representante!.Codigo;
		Cliente.CodCondicaoPagamento = CondicaoPagamento!.Codigo;
		Cliente.CodGrupoCliente = Grupo?.Codigo;
		Cliente.CodClasseRisco = ClasseRisco?.Codigo;
		Cliente.Telefone = Cliente.Telefone!.Replace("(", "").Replace(")", "").Replace("-", "");

		await _cadastroService.CriarAsync(Cliente, Contatos, Usuario);
		await Dialogo.AvisarAsync(T("FormCadClienteMsgClienteCadastrado"));
		await FecharAsync();
	});

	private static string? SemAspas(string? texto) => texto?.Replace("'", " ");

	/// <summary>Primeiro problema, na ordem em que o PegadaIOS verifica; null se estiver tudo certo.</summary>
	private async Task<string?> ValidarAsync()
	{
		var c = Cliente;
		return Obrigatorio(c.NomeFantasia, "FormCadClienteEntryNomeFantasia")
			?? Tamanho(c.NomeFantasia, 99, "FormCadClienteEntryNomeFantasia")
			?? Tamanho(c.Telefone, 15, "FormCadClienteFieldTelefone")
			?? Obrigatorio(c.RazaoSocial, "FormCadClienteEntryRazaoSocial")
			?? Obrigatorio(c.InscricaoEstadual, "FormCadClienteFieldIE")
			?? (PaisBrasil ? Obrigatorio(c.Cnpj, "FormCadClienteFieldCNPJ") : null)
			?? Obrigatorio(c.EmailNFE, "FormCadClienteLblEmailNFE")
			?? Obrigatorio(c.Endereco, "FormCadClienteLblEndereco")
			?? Obrigatorio(c.Cep, "FormCadClienteLblCEP")
			?? Obrigatorio(c.Bairro, "FormCadClienteFieldBairro")
			?? Obrigatorio(c.Telefone, "FormCadClienteFieldTelefone")
			?? Exigir(!PaisBrasil || !string.IsNullOrEmpty(c.Uf), "FormCadClienteMsgUFSelecionar")
			?? Exigir(!PaisBrasil || !string.IsNullOrEmpty(c.Cidade), "FormCadClienteMsgCidadeSelecionar")
			?? Exigir(Representante is not null, "FormCadClienteMsgRepresentanteSelecionar")
			?? Exigir(CondicaoPagamento is not null, "FormCadClienteMsgCondPgtoSelecionar")
			?? Tamanho(c.RazaoSocial, 99, "FormCadClienteEntryRazaoSocial")
			?? Tamanho(c.Endereco, 99, "FormCadClienteLblEndereco")
			?? Tamanho(c.Complemento, 60, "FormCadClienteFieldComplemento")
			?? Tamanho(c.Bairro, 50, "FormCadClienteFieldBairro")
			?? Tamanho(c.Cnpj, 20, "FormCadClienteFieldCNPJ")
			?? Tamanho(c.EmailNFE, 100, "FormCadClienteLblEmailNFE")
			?? Tamanho(c.InscricaoEstadual, 25, "FormCadClienteFieldIE")
			?? Tamanho(c.Suframa, 9, "FormCadClienteLblSuframa")
			?? Exigir(!PaisBrasil || CnpjHelper.Validar(c.Cnpj), "FormCadClienteMsgCnpjInvalido")
			?? Exigir(!PaisBrasil || await _cadastroService.BuscarPorCnpjAsync(CnpjHelper.Limpar(c.Cnpj)) is null, "FormCadClienteMsgCnpjJaExiste")
			?? (!string.IsNullOrEmpty(c.TipoChavePix) && string.IsNullOrEmpty(c.ChavePix) ? "Preencha o campo Chave Pix!" : null)
			?? (string.IsNullOrEmpty(c.TipoChavePix) && !string.IsNullOrEmpty(c.ChavePix) ? "Preencha o campo Tipo Chave Pix!" : null)
			?? Exigir(TemContatos, "FormCadClienteMsgCadastreContato");
	}

	private static string? Exigir(bool condicao, string mensagem) => condicao ? null : T(mensagem);

	private static string? Obrigatorio(string? valor, string campo) => MensagemCampo.Obrigatorio(valor, T(campo));

	private static string? Tamanho(string? valor, int maximo, string campo) => MensagemCampo.Tamanho(valor, maximo, T(campo));
}
