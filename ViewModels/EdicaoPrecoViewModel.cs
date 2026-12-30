using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>Percentuais do item, prontos para a faixa Financeiro | Nivel 2 a 5 | Total.</summary>
public class DescontosItem
{
	public DescontosItem(ItemCarrinho item, IEnumerable<DescontoRegistrado> registrados)
	{
		var doItem = registrados.Where(d => d.CodItemCarrinho == item.CodItemCarrinho).ToList();
		Valores = Enumerable.Range(2, 4)
			.Select(nivel => doItem.FirstOrDefault(d => d.Acumulador == nivel)?.Percentual ?? 0)
			.Prepend(item.PercDesc1)
			.Select(p => p.ToString("0.##", FormatoCarrinho.PtBr))
			.Append(item.DescontoTotal.ToString("N2", FormatoCarrinho.PtBr))
			.ToList();
	}

	/// <summary>Pedido do ERP: os percentuais do proprio item, sem o nivel 5; o total e a soma.</summary>
	public DescontosItem(IReadOnlyList<decimal> percentuais)
	{
		Valores = Enumerable.Range(0, 5)
			.Select(i => percentuais.ElementAtOrDefault(i).ToString("0.##", FormatoCarrinho.PtBr))
			.Append(percentuais.Sum().ToString("N2", FormatoCarrinho.PtBr))
			.ToList();
	}

	/// <summary>Financeiro, niveis 2 a 5 e total.</summary>
	public IReadOnlyList<string> Valores { get; }
}

/// <summary>"Editar preco liquido" (EdicaoItemCarrinhoViewController do PegadaIOS).</summary>
public partial class EdicaoPrecoViewModel : ObservableObject
{
	private readonly EdicaoItemCarrinhoService _edicaoService;
	private readonly ItemCarrinho _item;
	private readonly PrecoItemCarrinho _precos;
	private readonly Func<Task> _aoSalvar;

	[ObservableProperty] private string preco = string.Empty;
	[ObservableProperty] private string markup;
	[ObservableProperty] private string ajuste;
	[ObservableProperty] private string liquidoAposAjuste;

	public EdicaoPrecoViewModel(EdicaoItemCarrinhoService edicaoService, ItemCarrinho item, PrecoItemCarrinho precos, DescontosItem descontos, Func<Task> aoSalvar)
	{
		_edicaoService = edicaoService;
		_item = item;
		_precos = precos;
		_aoSalvar = aoSalvar;
		Descontos = descontos;
		markup = Valor(precos.Markup);
		ajuste = Valor(precos.ValorUnitarioLiquidoDif);
		liquidoAposAjuste = Valor(precos.ValorUnitarioLiquido);
	}

	public DescontosItem Descontos { get; }
	public string? Descricao => _precos.Descricao;
	public string PrecoBruto => Valor(_precos.ValorUnitario);
	public string LiquidoAntesAjuste => Valor(_precos.ValorUnitarioLiquidoOriginal);
	public string PrecoPVL => Valor(_precos.PrecoPVL);

	private static string T(string chave) => Traducao.Instancia[chave];

	private static string Valor(decimal? valor) => valor?.ToString("N2", FormatoCarrinho.PtBr) ?? string.Empty;

	private decimal? MarkupPara(decimal valor) => valor != 0 ? _precos.PrecoPVL / valor : null;

	/// <summary>Null se nao for um numero, ou se passar do desconto que o cliente permite (depois do aviso).</summary>
	private async Task<decimal?> LerPrecoAsync()
	{
		if (!decimal.TryParse(Preco.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var valor))
			return null;

		var original = _precos.ValorUnitarioLiquidoOriginal;
		if (valor > original - original * _precos.PercentualAjuste / 100)
			return valor;

		var liquido = _precos.ValorUnitarioLiquido;
		var alterado = liquido == 0 ? 0 : Math.Round((liquido - valor) / liquido * 100, 2);
		await Dialogo.AvisarAsync(
			$"{T("EdicaoPrecoItemMsgDescontoMaximo")} ({_precos.PercentualAjuste.ToString("0.##", FormatoCarrinho.PtBr)}%)\n" +
			$" {T("EdicaoPrecoItemMsgPercentualAlterado")} ({alterado.ToString("0.00", FormatoCarrinho.PtBr)}%)", T("GlobalTituloAtencao"));
		return null;
	}

	/// <summary>Mostra como ficam o ajuste e o markup, sem gravar.</summary>
	[RelayCommand]
	private async Task AplicarAsync()
	{
		if (await LerPrecoAsync() is not { } valor)
			return;

		Ajuste = Valor(Math.Round(_precos.ValorUnitarioLiquidoOriginal - valor, 2));
		LiquidoAposAjuste = Valor(valor);
		if (MarkupPara(valor) is { } novo)
			Markup = novo.ToString("0.00", FormatoCarrinho.PtBr);
	}

	[RelayCommand]
	private static Task CancelarAsync() => Dialogo.FecharModalAsync();

	[RelayCommand]
	private Task SalvarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (string.IsNullOrWhiteSpace(Preco))
		{
			await Dialogo.FecharModalAsync();
			return;
		}

		if (await LerPrecoAsync() is not { } valor)
			return;

		await _edicaoService.SalvarPrecoAsync(_item, valor, MarkupPara(valor));
		await Dialogo.FecharModalAsync();
		await _aoSalvar();
	});
}
