using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.Services.Pdf;

namespace PegadaMVM.ViewModels;

/// <summary>Popup "Impressao" do carrinho: abre o PDF dos pedidos marcados ou manda por e-mail.</summary>
public partial class ImpressaoCarrinhoViewModel(RelatorioPedidoService relatorioService, EmailPedidoService emailService, IReadOnlyList<Carrinho> carrinhos,
	Func<string, Func<Task>, Task> comEspera) : ObservableObject
{
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TextoBotao))]
	private bool porEmail;

	[ObservableProperty]
	private string? emails = carrinhos[0].Email;

	public string Codigos { get; } = string.Join(" , ", carrinhos.Select(c => c is Pedido pedido ? pedido.Numero : c.CodCarrinho));

	public string TextoBotao => Traducao.Instancia[PorEmail ? "CarrinhoImpressaoBtnEnviar" : "CarrinhoImpressaoBtnImprimir"];

	[RelayCommand]
	private void EscolherImprimir() => PorEmail = false;

	[RelayCommand]
	private void EscolherEmail() => PorEmail = true;

	[RelayCommand]
	private static Task VoltarAsync() => Dialogo.FecharModalAsync();

	/// <summary>O popup sai antes: o visualizador e o e-mail do iPad abrem por cima da tela do Carrinho.</summary>
	[RelayCommand]
	private Task ConfirmarAsync() => Dialogo.ProtegerAsync(async () =>
	{
		await Dialogo.FecharModalAsync();
		if (PorEmail)
		{
			await emailService.EnviarParaAsync(carrinhos, Emails ?? string.Empty, comEspera);
			return;
		}

		var arquivo = string.Empty;
		await comEspera(string.Empty, async () => arquivo = await relatorioService.GerarAsync(carrinhos));
		await VisualizadorPdf.AbrirAsync(arquivo);
	});
}
