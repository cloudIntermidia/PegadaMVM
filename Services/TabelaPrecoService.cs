using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>
/// Regra de selecao de tabela de preco portada do PegadaMV (Xamarin):
/// <c>MobiliVendas.Core/Utils/AtendimentoUtility</c> +
/// <c>MobiliVendas.Core.Infra/Repositories/TabelaPrecoRepository</c>, usada nas telas
/// <c>Pegada.Core/Views/Shared/NovoAtendimentoView</c> e
/// <c>MobiliVendas.Core/Views/Tablet/Catalogo/CatalogoPage</c>.
///
/// Regra central (TBT_PESSOA_TABELA_PRECO liga PESSOA -> TABELA):
///  1. As tabelas vinculadas ao CLIENTE tem prioridade.
///  2. Se o cliente nao tem nenhuma, usa as tabelas do VENDEDOR logado - resolvendo o
///     REPRESENTANTE real quando o logado e preposto (CodTipoPessoa = "3").
///  3. Sem cliente/atendimento, o Catalogo usa a tabela PADRAO da MARCA (TBT_MARCA.CodTabelaPreco).
///
/// A prioridade cliente -> vendedor e resolvida numa UNICA consulta
/// (PRO_TABELA_PRECO_PESSOA_GET, via EXISTS), entao a lista de tabelas e sempre 1 ida ao banco
/// (+ 1 pra achar o representante, so quando o logado e preposto). Todas as consultas so
/// retornam tabelas ativas (IndAtivo = 1) e vigentes hoje.
/// </summary>
public class TabelaPrecoService
{
	private readonly DatabaseService _databaseService;
	private readonly SessaoService _sessaoService;

	public TabelaPrecoService(DatabaseService databaseService, SessaoService sessaoService)
	{
		_databaseService = databaseService;
		_sessaoService = sessaoService;
	}

	/// <summary>
	/// PRO_TABELA_PRECO_PESSOA_GET: lista de tabelas do CLIENTE (@codPessoaCliente); se o
	/// cliente nao tiver nenhuma vinculada, as do VENDEDOR/representante logado. Uma unica
	/// consulta. Usada tanto pela resolucao automatica (Novo Atendimento ao escolher o cliente)
	/// quanto pelo seletor manual "Tabela de Preço".
	/// </summary>
	public async Task<List<TabelaPreco>> BuscarTabelasDoClienteAsync(string? codPessoaCliente)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("PRO_TABELA_PRECO_PESSOA_GET", "Query", new
		{
			CodPessoaCliente = string.IsNullOrEmpty(codPessoaCliente) ? null : codPessoaCliente,
			CodPessoaVendedor = await ResolverCodVendedorAsync(),
		});
		return await conexao.QueryAsync<TabelaPreco>(sql, parametros);
	}

	/// <summary>
	/// AtendimentoUtility.SelecionarTabelaPrecoInit: resolucao AUTOMATICA da tabela ao escolher
	/// o cliente na tela de Novo Atendimento - a PRIMEIRA da lista (tabelas do cliente, ou do
	/// vendedor/representante se o cliente nao tiver nenhuma).
	///
	/// (A referencia retorna null quando o cliente TEM tabelas - provavel bug, porque
	/// SelecaoTabelaPrecoFromInit chama .Descricao direto e quebraria; aqui, nesse caso, pega
	/// a primeira tabela do cliente.)
	/// </summary>
	public async Task<TabelaPreco?> ResolverTabelaInicialAsync(string? codPessoaCliente)
	{
		if (string.IsNullOrEmpty(codPessoaCliente))
			throw new InvalidOperationException("Selecione pelo menos um cliente para seleção de tabela de preço.");

		return (await BuscarTabelasDoClienteAsync(codPessoaCliente)).FirstOrDefault();
	}

	/// <summary>
	/// PRO_TABELA_PRECO_PADRAO_GET / ITabelaPrecoRepository.BuscarTabelaDePrecoPadrao: a tabela
	/// vinculada a marca do vendedor (TBT_MARCA.CodTabelaPreco). Usada no Catalogo sem atendimento.
	/// </summary>
	public async Task<TabelaPreco?> BuscarTabelaPadraoAsync(string? codMarca)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("PRO_TABELA_PRECO_PADRAO_GET", "Query", new
		{
			CodTabelaPreco = "-1",
			CodMarca = string.IsNullOrEmpty(codMarca) ? "-1" : codMarca,
		});
		return (await conexao.QueryAsync<TabelaPreco>(sql, parametros)).FirstOrDefault();
	}

	/// <summary>
	/// PRO_TABELA_PRECO_CODE_GET / BuscarTabelaPrecoPorCode: resolve o nome (Descricao) de uma
	/// tabela pelo codigo - pra mostrar a tabela ja vinculada ao atendimento no botao do Catalogo.
	/// </summary>
	public async Task<TabelaPreco?> BuscarTabelaPorCodigoAsync(string? codTabelaPreco)
	{
		if (string.IsNullOrEmpty(codTabelaPreco))
			return null;

		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("PRO_TABELA_PRECO_CODE_GET", "Query", new { CodTabelaPreco = codTabelaPreco });
		return (await conexao.QueryAsync<TabelaPreco>(sql, parametros)).FirstOrDefault();
	}

	/// <summary>
	/// CodPessoa do vendedor pra regra de tabela de preco: o proprio usuario logado, exceto
	/// quando ele e preposto (CodTipoPessoa = "3") - ai e o CodPessoa do representante dele
	/// (PRO_REPRESENTANTE_POR_PESSOA_GET, equivalente ao PRO_PESSOA_GET da referencia).
	/// </summary>
	private async Task<string?> ResolverCodVendedorAsync()
	{
		var usuario = _sessaoService.UsuarioLogado;
		var codPessoa = usuario?.CodPessoa;

		if (string.IsNullOrEmpty(codPessoa) || usuario?.CodTipoPessoa != "3")
			return codPessoa;

		try
		{
			var conexao = await _databaseService.ObterConexaoAsync();
			var (sql, parametros) = ManagerQuery.MakeSql("PRO_REPRESENTANTE_POR_PESSOA_GET", "Query", new { CodPessoaVendedor = codPessoa });
			var codRepresentante = await conexao.ExecuteScalarAsync<string>(sql, parametros);
			return string.IsNullOrEmpty(codRepresentante) ? codPessoa : codRepresentante;
		}
		catch
		{
			return codPessoa;
		}
	}
}
