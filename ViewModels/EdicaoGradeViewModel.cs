using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Views;

namespace PegadaMVM.ViewModels;

/// <summary>Alteracao de grade dos itens do carrinho (EdicaoGradeItemCarrinhoViewController do PegadaIOS).</summary>
public partial class EdicaoGradeViewModel : ObservableObject
{
	private static readonly TimeSpan DuracaoAviso = TimeSpan.FromSeconds(3);

	private readonly EdicaoItemCarrinhoService _edicaoService;
	private readonly IReadOnlyList<ItemCarrinho> _itens;
	private readonly string _codPessoaCliente;
	private readonly IReadOnlyList<int> _corrugados;
	private readonly Func<Task> _aoSalvar;
	private int _sequenciaAviso;
	private bool _salvando;

	[ObservableProperty]
	private string? aviso;

	private EdicaoGradeViewModel(EdicaoItemCarrinhoService edicaoService, IReadOnlyList<ItemCarrinho> itens, string codPessoaCliente,
		IReadOnlyList<int> corrugados, bool avulso, IReadOnlyList<GradeTamanho> grade, Func<Task> aoSalvar)
	{
		_edicaoService = edicaoService;
		_itens = itens;
		_codPessoaCliente = codPessoaCliente;
		_corrugados = corrugados;
		_aoSalvar = aoSalvar;
		Avulso = avulso;
		Grade = grade;
	}

	public bool Avulso { get; }

	public IReadOnlyList<GradeTamanho> Grade { get; }

	public string Descricao => _itens.Count > 1 ? "Produtos: " + string.Join(", ", _itens.Select(i => i.CodProduto)) : _itens[0].Descricao ?? string.Empty;

	public string ValorUnitario => _itens[0].ValorUnitario.ToString("C2", FormatoCarrinho.PtBr);

	public string Tamanhos => _corrugados.Count == 0 ? string.Empty : "Tamanhos: " + string.Join("-", _corrugados.Order());

	public int Caixas => Math.Max(1, _itens[0].QtdCaixa);

	public int Total => Grade.Sum(g => g.Qtd);

	private static string T(string chave) => Traducao.Instancia[chave];

	/// <summary>Null, depois do aviso, se os itens nao podem ser editados juntos.</summary>
	public static async Task<EdicaoGradeViewModel?> CriarAsync(EdicaoItemCarrinhoService edicaoService, CarrinhoService carrinhoService,
		Carrinho carrinho, IReadOnlyList<ItemCarrinho> itens, Func<Task> aoSalvar)
	{
		var primeiro = itens[0];
		var avulso = await edicaoService.EhAvulsoAsync(primeiro);
		if (!avulso && carrinho.EhProntaEntrega)
			return await RecusarAsync("Na Pronta Entrega só itens de Estoque Avulso podem ser editados.");
		if (avulso && itens.Count > 1)
			return await RecusarAsync("Itens de Estoque Avulso são editados um por vez. Marque somente um item.");

		var grade = await edicaoService.BuscarGradeAsync(primeiro, carrinho.CodPessoaCliente);
		var incompativeis = new List<ItemCarrinho>();
		foreach (var item in itens.Skip(1))
			if (!Numeracao(await edicaoService.BuscarGradeAsync(item, carrinho.CodPessoaCliente)).SequenceEqual(Numeracao(grade)))
				incompativeis.Add(item);

		if (incompativeis.Count > 0)
		{
			incompativeis.ForEach(i => i.Marcado = false);
			return await RecusarAsync(T("EdicaoGradeMsgMultiplasGrades"));
		}

		if (grade.Count == 0)
			return await RecusarAsync(T("EdicaoGradeMsgGradeNaoEncontrada"));

		IReadOnlyList<int> corrugados = [];
		if (avulso)
			grade = ComMaximos(grade, await edicaoService.BuscarMaximosAvulsoAsync(primeiro));
		else if (primeiro.CodModelo is { } codModelo && await carrinhoService.ExigeCorrugadoAsync(carrinho.CodTipoPedido))
			corrugados = await carrinhoService.BuscarCorrugadosAsync(codModelo);

		return new EdicaoGradeViewModel(edicaoService, itens, carrinho.CodPessoaCliente, corrugados, avulso, grade, aoSalvar);

		static IEnumerable<string?> Numeracao(IEnumerable<GradeTamanho> tamanhos) => tamanhos.Select(EdicaoItemCarrinhoService.Numeracao);

		static async Task<EdicaoGradeViewModel?> RecusarAsync(string mensagem)
		{
			await Dialogo.AvisarAsync(mensagem, T("GlobalAtencaoIOS"));
			return null;
		}
	}

	/// <summary>Os tamanhos que a caixa avulsa tem ou que ja foram pedidos.</summary>
	private static List<GradeTamanho> ComMaximos(IEnumerable<GradeTamanho> grade, Dictionary<string, int> maximos) => grade
		.Where(g => g.Qtd > 0 || maximos.ContainsKey(g.CodDerivacao))
		.Select(g => new GradeTamanho
		{
			CodDerivacao = g.CodDerivacao,
			CodGrade = g.CodGrade,
			Descricao = g.Descricao,
			DescricaoOriginal = g.DescricaoOriginal,
			Qtd = g.Qtd,
			Maximo = maximos.GetValueOrDefault(g.CodDerivacao),
		})
		.ToList();

	[RelayCommand]
	private void Aumentar(GradeTamanho tamanho)
	{
		if (tamanho.Qtd >= tamanho.Maximo)
		{
			_ = AvisarLimiteAsync($"Tamanho {tamanho.Descricao}: máximo de {tamanho.Maximo} par(es) disponível(is).");
			return;
		}

		tamanho.Qtd++;
		OnPropertyChanged(nameof(Total));
	}

	[RelayCommand]
	private void Diminuir(GradeTamanho tamanho)
	{
		if (tamanho.Qtd == 0)
			return;

		tamanho.Qtd--;
		OnPropertyChanged(nameof(Total));
	}

	private async Task AvisarLimiteAsync(string mensagem)
	{
		var sequencia = ++_sequenciaAviso;
		Aviso = mensagem;
		await Task.Delay(DuracaoAviso);
		if (sequencia == _sequenciaAviso)
			Aviso = null;
	}

	[RelayCommand]
	private static Task CancelarAsync() => Dialogo.FecharModalAsync();

	[RelayCommand]
	private async Task SalvarAsync()
	{
		if (_salvando)
			return;

		_salvando = true;
		try
		{
			await SalvarGradeAsync();
		}
		catch (Exception ex)
		{
			await Dialogo.AvisarAsync($"{T("EdicaoGradeMsgProblema")}\n{T("GlobalErroIOS")}: {ex.Message}", T("GlobalAtencaoIOS"));
		}
		finally
		{
			_salvando = false;
		}
	}

	private async Task SalvarGradeAsync()
	{
		if (Total == 0)
		{
			await Dialogo.AvisarAsync(T("EdicaoGradeMsgInformeQtd"), T("GlobalAtencaoIOS"));
			return;
		}

		if (_corrugados.Count > 0 && !_corrugados.Contains(Total))
		{
			var digitada = Grade.Select(g => g.Copiar(g.Qtd)).ToList();
			await Dialogo.FecharModalAsync();
			await Dialogo.AbrirModalAsync(new EncaixotamentoPage(new EncaixotamentoViewModel(digitada, _corrugados, SalvarCaixasAsync)));
			return;
		}

		if (Avulso)
		{
			// O saldo e conferido de novo: outro item pode ter levado os pares enquanto a tela estava aberta.
			var maximos = await _edicaoService.BuscarMaximosAvulsoAsync(_itens[0]);
			if (Grade.FirstOrDefault(g => g.Qtd > maximos.GetValueOrDefault(g.CodDerivacao)) is { } acima)
			{
				await Dialogo.AvisarAsync($"Tamanho {acima.Descricao}: só há {maximos.GetValueOrDefault(acima.CodDerivacao)} par(es) disponível(is).", T("GlobalAtencaoIOS"));
				return;
			}
		}

		await _edicaoService.SalvarGradeAsync(_itens, _codPessoaCliente, Grade, caixas: null);
		await Dialogo.AvisarAsync(T("EdicaoGradeMsgSucesso"), T("GlobalEdicaoIOS"));
		await Dialogo.FecharModalAsync();
		await _aoSalvar();
	}

	private Task SalvarCaixasAsync(IReadOnlyList<ItemInclusao> caixas) => Dialogo.ProtegerAsync(async () =>
	{
		var novos = await _edicaoService.SalvarGradeAsync(_itens, _codPessoaCliente, Grade, caixas);
		await _aoSalvar();

		var carrinhos = string.Join(", ", _itens.Select(i => i.CodCarrinho).Distinct());
		await Dialogo.AvisarAsync(novos switch
		{
			0 => "Item atualizado com sucesso!",
			1 => $"Item incluído no carrinho: {carrinhos}",
			_ => $"Foram incluído(s) {novos} item(s) nos respectivo(s) carrinho(s): {carrinhos}",
		}, "Atendimento");
	});
}
