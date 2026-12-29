using PegadaMVM.Models;
using PegadaMVM.Services;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Controls;

/// <summary>
/// Icone de estoque do Catalogo, das Combinacoes e do Detalhe: o toque abre a Pronta Entrega ja filtrada pelo produto
/// (com PorModelo, pelo modelo inteiro) e pelo tipo de estoque do icone.
/// </summary>
public class IconeEstoque : Image
{
	public static readonly BindableProperty ProdutoProperty =
		BindableProperty.Create(nameof(Produto), typeof(ModeloCatalogo), typeof(IconeEstoque));

	public IconeEstoque()
	{
		var toque = new TapGestureRecognizer();
		toque.Tapped += async (_, _) => await Dialogo.ProtegerAsync(AbrirAsync);
		GestureRecognizers.Add(toque);
	}

	public ModeloCatalogo? Produto
	{
		get => (ModeloCatalogo?)GetValue(ProdutoProperty);
		set => SetValue(ProdutoProperty, value);
	}

	public TipoEstoquePE Tipo { get; set; }

	public bool PorModelo { get; set; }

	private async Task AbrirAsync()
	{
		if (Produto is not { } produto || IPlatformApplication.Current?.Services is not { } servicos)
			return;

		var navegacao = servicos.GetRequiredService<ConteudoNavegacaoService>();

		// Quem nao vende estoque futuro pelo app compra pelo site.
		if (Tipo == TipoEstoquePE.Futuro && !await servicos.GetRequiredService<ProntaEntregaService>().VendeEstoqueFuturoAsync())
		{
			navegacao.AbrirAba(Abas.PedidoFacil);
			return;
		}

		// Caminhao sem estoque disponivel: pesquisa o produto em todos os estoques.
		TipoEstoquePE? estoque = Tipo != TipoEstoquePE.Disponivel || produto.ExibeProntaEntrega || produto.Estoque > 0 ? Tipo : null;
		navegacao.AbrirProntaEntrega(new PedidoProntaEntrega(PorModelo ? produto.CodModelo : produto.CodProduto, estoque));
	}
}
