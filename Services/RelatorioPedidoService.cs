using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services.Pdf;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>Relatorio de Pedidos: o PDF impresso ou anexado ao e-mail.</summary>
public class RelatorioPedidoService(
	DatabaseService databaseService,
	ParametroSincronizacaoStore parametros,
	CarrinhoTelaService carrinhoTelaService,
	PedidoService pedidoService,
	ImagensRelatorioService imagensService)
{
	private const int LadoFoto = 250;
	private const int TamanhoCodigoNoNome = 11;

	/// <summary>Devolve o caminho do PDF gerado.</summary>
	public async Task<string> GerarAsync(IReadOnlyList<Carrinho> carrinhos)
	{
		var pedidos = new List<PedidoImpresso>();
		foreach (var carrinho in carrinhos)
		{
			var (itens, grades) = carrinho is Pedido { EhDoErp: true } pedido
				? await pedidoService.BuscarImpressaoAsync(pedido)
				: await BuscarDoCarrinhoAsync(carrinho);
			pedidos.Add(new PedidoImpresso(carrinho, await BuscarEnderecoAsync(carrinho.CodPessoaCliente), itens, grades));
		}

		var fotos = imagensService.LerFotos(pedidos.SelectMany(p => p.Itens).Select(i => i.CodProdutoFoto), LadoFoto);
		var dados = new ImpressaoPedido
		{
			Versao = await parametros.ObterValorAsync("VERSAOSISTEMA_XAM") ?? string.Empty,
			Logo = await imagensService.BuscarLogoAsync(),
			Pedidos = pedidos,
			BuscarFotoAsync = codigo => fotos[codigo],
		};

		// So os codigos curtos (do ERP) entram no nome.
		var codigos = string.Concat(carrinhos
			.Select(c => string.IsNullOrEmpty(c.CodPedido) ? c.CodCarrinho : c.CodPedido)
			.Where(c => c.Length < TamanhoCodigoNoNome)
			.Select(c => " " + c));
		var arquivo = Path.Combine(FileSystem.CacheDirectory, $"{Traducao.Instancia["PdfLblPedidoArquivo"]} Pegada{codigos}.PDF");
		await Task.Run(() => RelatorioPedidoPdf.GerarAsync(arquivo, dados, chave => Traducao.Instancia[chave]));
		return arquivo;
	}

	private async Task<(List<ItemCarrinho> Itens, Dictionary<int, List<GradeTamanho>> Grades)> BuscarDoCarrinhoAsync(Carrinho carrinho)
	{
		var itens = await carrinhoTelaService.BuscarItensAsync(carrinho.CodCarrinho);
		var grades = new Dictionary<int, List<GradeTamanho>>();
		foreach (var item in itens)
			grades[item.CodItemCarrinho] = await carrinhoTelaService.BuscarGradeAsync(item, carrinho.CodPessoaCliente);
		return (itens, grades);
	}

	private async Task<EnderecoCliente?> BuscarEnderecoAsync(string codPessoaCliente)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql("CLI_ENDERECO_PRINCIPAL_GET", "Query", new { CodPessoaCliente = codPessoaCliente });
		return (await conexao.QueryAsync<EnderecoCliente>(sql, valores)).FirstOrDefault();
	}
}
