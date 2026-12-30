using PegadaMVM.Services.Sync;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services.Pdf;

namespace PegadaMVM.Services;

/// <summary>A lista da tela e o que mais aparece no cabecalho do relatorio.</summary>
public record PedidoRelatorioPE(
	IReadOnlyList<ModeloProntaEntrega> Itens,
	ConsultaProntaEntrega? Consulta,
	string Segmento,
	string Fabrica,
	string Linha,
	bool ExibirPreco,
	string? CodPessoaCliente);

/// <summary>Imprimir da Pronta Entrega: junta grades, fotos e logo e gera o PDF.</summary>
public class RelatorioProntaEntregaService(
	ProntaEntregaService prontaEntregaService,
	ImagensRelatorioService imagensService,
	ParametroSincronizacaoStore parametros)
{
	/// <summary>A foto sai com 100x75 pontos: 250 pixels bastam para o zoom e deixam o PDF leve.</summary>
	private const int LadoFoto = 250;

	/// <summary>Devolve o caminho do PDF gerado.</summary>
	public async Task<string> GerarAsync(PedidoRelatorioPE pedido)
	{
		var (estrangeiro, grades) = await prontaEntregaService.BuscarGradesRelatorioAsync(pedido.CodPessoaCliente);
		var fotos = imagensService.LerFotos(pedido.Itens.Select(i => i.CodProdutoFoto), LadoFoto);

		var dados = new ImpressaoProntaEntrega
		{
			Versao = await parametros.ObterVersaoSistemaAsync(),
			Logo = await imagensService.BuscarLogoAsync(),
			Consulta = pedido.Consulta,
			Segmento = pedido.Segmento,
			Fabrica = pedido.Fabrica,
			Linha = pedido.Linha,
			ExibirPreco = pedido.ExibirPreco,
			Estrangeiro = estrangeiro,
			Itens = pedido.Itens,
			Grades = item => grades.TryGetValue((item.CodProduto, item.CodFabrica, item.DataDisponibilidade), out var doItem) ? doItem : [],
			BuscarFotoAsync = codigo => fotos[codigo],
		};

		var arquivo = Path.Combine(FileSystem.CacheDirectory, $"ItensProntaEntrega-{DateTime.Now:yyMMdd}.pdf");
		await Task.Run(() => RelatorioProntaEntregaPdf.GerarAsync(arquivo, dados, chave => Traducao.Instancia[chave]));
		return arquivo;
	}
}
