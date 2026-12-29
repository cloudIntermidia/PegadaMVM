using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using PegadaMVM.Controls;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Fechamento dos carrinhos marcados (EdicaoCarrinhoViewController do PegadaIOS). Os campos vem do carrinho exibido.</summary>
public partial class FechamentoViewModel(FechamentoService fechamentoService, ContatoService contatoService, CarrinhoTelaService carrinhoTelaService,
	IServiceProvider serviceProvider, Carrinho exibido, IReadOnlyList<Carrinho> carrinhos, Func<Task> aoSalvar) : ObservableObject
{
	/// <summary>Neste tipo de pedido nao ha minimo por duplicata.</summary>
	private const string TipoSemMinimoParcela = "23";

	private IReadOnlyList<OpcaoFiltro> _condicoes = [];
	private IReadOnlyList<OpcaoFiltro> _clientesEntrega = [];
	private IReadOnlyList<SemanaProducao> _semanas = [];
	private bool _salvando;

	[ObservableProperty]
	private PedidoOpcoes? opcoes;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(PodeSalvar))]
	private bool contatoPendente;

	[ObservableProperty]
	private CondicaoPagamento? condicao;

	[ObservableProperty]
	private SemanaProducao? semana;

	[ObservableProperty]
	private OpcaoFiltro? clienteEntrega;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(DataEntregaTexto))]
	private DateTime? dataEntrega;

	[ObservableProperty] private string? diasBonificacao;
	[ObservableProperty] private string? ordemCompra;
	[ObservableProperty] private string? diasFatAntecipado;
	[ObservableProperty] private bool fatParcial;
	[ObservableProperty] private bool fatAntecipado;
	[ObservableProperty] private bool precoLiquido;
	[ObservableProperty] private bool calendarioAberto;
	[ObservableProperty] private DateTime? dataMinima;
	[ObservableProperty] private DateTime? dataMaxima;

	public string Codigos { get; } = string.Join(", ", carrinhos.Select(c => c.CodCarrinho));
	public bool PodeSalvar => !ContatoPendente;
	public bool MostraSemana => !exibido.EhProntaEntrega;
	public bool PermiteAlterarCondicao => exibido.ClientePermiteAlterarCondicao == 1;
	public bool MostraPrecoLiquido => exibido.CompraPrecoLiquido == 1;
	public string? DataEntregaTexto => DataEntrega?.ToString("dd-MM-yyyy");

	private static string T(string chave) => Traducao.Instancia[chave];

	private static Task AvisarAsync(string mensagem) => Dialogo.AvisarAsync(mensagem, T("GlobalTituloAtencao"));

	[RelayCommand]
	private Task CarregarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		await ValidarContatoAsync();
		await CarregarCondicoesAsync();
		if (MostraSemana)
			await CarregarSemanasAsync();
		_clientesEntrega = await fechamentoService.BuscarClientesEntregaAsync(exibido.CodPessoaCliente);

		OrdemCompra = exibido.OrdemCompra;
		DiasBonificacao = exibido.DiasBonificacao;
		PrecoLiquido = exibido.IndPrecoLiquido == 1;
		FatAntecipado = exibido.AceitaFaturamentoAntecipado == "2" && !exibido.EhProntaEntrega;
		FatParcial = string.IsNullOrEmpty(exibido.FaturamentoParcialGravado) ? exibido.AceitaFaturamentoParcial == "1" : exibido.FaturamentoParcialGravado == "2";
		DiasFatAntecipado = FatAntecipado && double.TryParse(exibido.DiasFatAntecipado, out var dias) && dias > 0 ? ((int)dias).ToString() : null;

		// Vale o cliente gravado, mesmo que ja nao esteja entre as opcoes.
		if (exibido.CodClienteEntrega is { Length: > 0 } codigo)
			ClienteEntrega = _clientesEntrega.FirstOrDefault(c => c.Codigo == codigo) ?? await fechamentoService.BuscarClienteAsync(codigo);

		DataEntrega = exibido.DataEntrega ?? Semana?.DataInicial;
	});

	private async Task ValidarContatoAsync() => ContatoPendente = await contatoService.ContatoPendenteAsync(exibido.CodPessoaCliente);

	private async Task CarregarCondicoesAsync()
	{
		_condicoes = await fechamentoService.BuscarCondicoesAsync();
		if (!string.IsNullOrEmpty(exibido.CodCondicaoPagamento))
		{
			Condicao = await fechamentoService.BuscarCondicaoAsync(exibido.CodCondicaoPagamento);
			return;
		}

		if (await fechamentoService.BuscarCondicaoDoClienteAsync(exibido.CodPessoaCliente) is not { } doCliente)
			return;

		Condicao = doCliente;
		var opcao = new OpcaoFiltro { Codigo = doCliente.Codigo, Descricao = doCliente.Descricao };

		// Cliente cadastrado no iPad (codigo com ponto) so usa a condicao dele.
		if (exibido.CodPessoaCliente.Contains('.'))
			_condicoes = [opcao];
		else if (_condicoes.All(c => c.Codigo != doCliente.Codigo))
			_condicoes = [opcao, .. _condicoes];
	}

	private async Task CarregarSemanasAsync()
	{
		_semanas = await fechamentoService.BuscarSemanasAsync(exibido);
		if (exibido.CodSemana is null or "" or "0")
			return;

		// Com validacao de prazo, a semana gravada so vale enquanto estiver entre as permitidas.
		if (exibido.IndValidaPrazo == 0 || _semanas.Any(s => s.CodSemana == exibido.CodSemana))
			Semana = await fechamentoService.BuscarSemanaAsync(exibido.CodSemana);
	}

	[RelayCommand]
	private void EscolherCondicao()
	{
		if (PermiteAlterarCondicao)
			Opcoes = new PedidoOpcoes(_condicoes, async o => await Dialogo.ProtegerAsync(async () => Condicao = await fechamentoService.BuscarCondicaoAsync(o.Codigo)));
	}

	[RelayCommand]
	private void EscolherSemana() => Opcoes = new PedidoOpcoes(
		_semanas.Select(s => new OpcaoFiltro { Codigo = s.CodSemana, Descricao = s.Descricao }).ToList(),
		o =>
		{
			Semana = _semanas.First(s => s.CodSemana == o.Codigo);
			DataEntrega = Semana.DataInicial;
		});

	[RelayCommand]
	private void EscolherClienteEntrega() => Opcoes = new PedidoOpcoes(_clientesEntrega, o => ClienteEntrega = o);

	[RelayCommand]
	private Task EscolherDataAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Semana is null && MostraSemana)
		{
			await AvisarAsync(T("FechamentoMsgSelecioneSemanaAntes"));
			return;
		}

		DataMinima = MostraSemana ? Semana!.DataInicial : await BuscarDataMinimaProntaEntregaAsync();
		DataMaxima = Semana?.DataFinal;
		CalendarioAberto = true;
	});

	private async Task<DateTime> BuscarDataMinimaProntaEntregaAsync()
	{
		var amanha = DateTime.Today.AddDays(1);
		return await fechamentoService.BuscarDataEstoqueFuturoAsync(exibido.CodCarrinho) is { } futuro && futuro > amanha ? futuro : amanha;
	}

	[RelayCommand]
	private void DefinirData(DateTime data)
	{
		DataEntrega = data;
		CalendarioAberto = false;
	}

	[RelayCommand]
	private void FecharCalendario() => CalendarioAberto = false;

	[RelayCommand]
	private void AlternarPrecoLiquido() => PrecoLiquido = !PrecoLiquido;

	[RelayCommand]
	private Task AtualizarContatosAsync() => Dialogo.AbrirModalAsync(new ContatosClientePage(new ContatosClienteViewModel(
		contatoService, serviceProvider, exibido.CodPessoaCliente,
		string.IsNullOrEmpty(exibido.RazaoSocial) ? exibido.CodPessoaCliente : exibido.RazaoSocial,
		() => Dialogo.ProtegerAsync(ValidarContatoAsync))));

	[RelayCommand]
	private static Task VoltarAsync() => Dialogo.FecharModalAsync();

	[RelayCommand]
	private async Task SalvarAsync()
	{
		if (_salvando)
			return;

		_salvando = true;
		try
		{
			await ValidarESalvarAsync();
		}
		catch (Exception ex)
		{
			await AvisarAsync($"{T("FechamentoMsgErroSalvar")}\n{ex.Message}");
		}
		finally
		{
			_salvando = false;
		}
	}

	private async Task ValidarESalvarAsync()
	{
		if (await ValidarCamposAsync() is { } erro)
		{
			await AvisarAsync(erro);
			return;
		}

		var comissoes = new Dictionary<string, decimal?>();
		foreach (var carrinho in carrinhos)
		{
			var (recusa, comissao) = await ValidarCarrinhoAsync(carrinho);
			if (recusa is not null)
			{
				await AvisarAsync(recusa);
				return;
			}

			comissoes[carrinho.CodCarrinho] = comissao;
		}

		// Trocar a condicao refaz os precos liquidos editados.
		if (Condicao!.Codigo != exibido.CodCondicaoPagamento && PrecoLiquido
			&& !await Dialogo.PerguntarAsync(T("FechamentoMsgPrecosEditados"), T("GlobalTituloAtencao"), T("PegCadClienteBtnSim"), T("PegCadClienteBtnNao")))
			return;

		var dados = new DadosFechamento(Condicao.Codigo, DataEntrega!.Value, FatAntecipado, FatParcial, Semana?.CodSemana,
			DiasBonificacao, OrdemCompra, LerDiasFatAntecipado() ?? 0, ClienteEntrega?.Codigo);
		await fechamentoService.SalvarAsync(dados, carrinhos.Select(c => (c.CodCarrinho, comissoes[c.CodCarrinho],
			PrecoLiquido ? 1 : c.CodCarrinho == exibido.CodCarrinho ? 0 : c.IndPrecoLiquido)));

		await AvisarAsync(T("FechamentoMsgSalvoSucesso"));
		await Dialogo.FecharModalAsync();
		await aoSalvar();
	}

	private async Task<string?> ValidarCamposAsync()
	{
		if (ContatoPendente)
			return T("FechamentoMsgContatoPendente");

		foreach (var carrinho in carrinhos)
			if (await carrinhoTelaService.TemItemSemGradeAsync(carrinho.CodCarrinho))
				return DoCarrinho(carrinho, $"{T("FechamentoMsgItensSemGrade")} {T("FechamentoMsgPreenchaGrade")}");

		if (Condicao is null)
			return T("FechamentoMsgSelecioneCondPgto");
		if (Semana is null && MostraSemana)
			return T("FechamentoMsgSelecioneSemana");
		if (DataEntrega is null)
			return T("FechamentoMsgSelecioneDiaFaturamento");
		return DataEntrega.Value.Date < DateTime.Today ? T("FechamentoMsgDataFaturamentoInvalida") : null;
	}

	private async Task<(string? Recusa, decimal? Comissao)> ValidarCarrinhoAsync(Carrinho carrinho)
	{
		if (carrinho.CodTipoPedido != TipoSemMinimoParcela)
		{
			var duplicata = Condicao!.QtdParcela > 0 ? carrinho.ValorTotalLiquido / Condicao.QtdParcela : carrinho.ValorTotalLiquido;
			var minimo = await fechamentoService.BuscarParametroAsync(carrinho.CodTipoPedido, FechamentoService.ParametroMinimoParcela);
			if (duplicata < minimo)
				return (DoCarrinho(carrinho, $"{T("FechamentoMsgMinimoDuplicata")}{minimo:0.00}!"), null);
		}

		var comissao = carrinho.PercentualComissaoRep;
		if (DiasBonificacao?.Trim() is { Length: > 0 } dias && dias != "0")
		{
			if (await fechamentoService.BuscarAbatimentoComissaoAsync(carrinho.CodTipoPedido, dias) is not { } abatimento)
				return (T("FechamentoMsgPrazoExtraNaoPermitido"), null);

			comissao = abatimento - await fechamentoService.BuscarComissaoAsync(carrinho.CodPessoaRepresentante ?? string.Empty);
		}

		if (FatAntecipado)
		{
			if (LerDiasFatAntecipado() is not { } antecipados)
				return (T("FechamentoMsgDiasFatAntecipadoPreencher"), null);
			if (carrinho.DiasFatAntecipadoCliente < antecipados)
				return (DoCarrinho(carrinho, T("FechamentoMsgPrazoDiasFatMaiorPermitido")), null);
			if (DataEntrega!.Value.Date.AddDays(-antecipados) <= DateTime.Today)
				return (T("FechamentoMsgPrazoDiasFatInvalido"), null);
		}

		var quantidade = await fechamentoService.BuscarParametroAsync(carrinho.CodTipoPedido, FechamentoService.ParametroQuantidadeMinima);
		return carrinho.QtdTotal < quantidade
			? (DoCarrinho(carrinho, $"{T("FechamentoMsgQtdMinima")} {quantidade:0.##}. "), null)
			: (null, comissao);
	}

	private int? LerDiasFatAntecipado() => FatAntecipado && int.TryParse(DiasFatAntecipado, out var dias) ? dias : null;

	/// <summary>Com varios carrinhos, o aviso diz de qual e.</summary>
	private string DoCarrinho(Carrinho carrinho, string mensagem) => carrinhos.Count > 1 ? $"{carrinho.CodCarrinho}: {mensagem}" : mensagem;
}
