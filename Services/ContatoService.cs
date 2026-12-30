using System.Globalization;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>Contatos e e-mail de um cliente ja gravado (ContatoRepository do PegadaMV).</summary>
public class ContatoService(DatabaseService databaseService)
{
	private Task<T> LerAsync<T>(string nome, string codPessoaCliente) => LerAsync<T>(nome, new { CodPessoaCliente = codPessoaCliente });

	private async Task<T> LerAsync<T>(string nome, object filtro)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql(nome, "Query", filtro);
		return await conexao.ExecuteScalarAsync<T>(sql, valores);
	}

	private Task<List<T>> ConsultarAsync<T>(string nome, string codPessoaCliente) where T : new() =>
		ConsultarAsync<T>(nome, new { CodPessoaCliente = codPessoaCliente });

	private async Task<List<T>> ConsultarAsync<T>(string nome, object filtro) where T : new()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valores) = ManagerQuery.MakeSql(nome, "Query", filtro);
		return await conexao.QueryAsync<T>(sql, valores);
	}

	private async Task GravarAsync(string nome, object valores)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Command", valores);
		await conexao.ExecuteAsync(sql, valoresSql);
	}

	/// <summary>Altera o contato e devolve o cliente para "em digitacao", tudo ou nada.</summary>
	private async Task GravarContatoAsync(string nome, string codPessoaCliente, object valores)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, valoresSql) = ManagerQuery.MakeSql(nome, "Command", valores);
		var (sqlCliente, valoresCliente) = ManagerQuery.MakeSql("CLI_EM_DIGITACAO_UPDATE", "Command", new { CodPessoaCliente = codPessoaCliente });
		await conexao.RunInTransactionAsync(c =>
		{
			c.Execute(sql, valoresSql);
			c.Execute(sqlCliente, valoresCliente);
		});
	}

	public Task<List<ContatoCliente>> BuscarContatosAsync(string codPessoaCliente) => ConsultarAsync<ContatoCliente>("CLI_CONTATOS_GET", codPessoaCliente);

	/// <summary>Contatos de toda a rede, inclusive os inativos.</summary>
	public Task<List<ContatoCliente>> BuscarContatosDoGrupoAsync(string codGrupoCliente) =>
		ConsultarAsync<ContatoCliente>("CLI_CONTATOS_GRUPO_GET", new { CodGrupoCliente = codGrupoCliente });

	/// <summary>Outro contato do cliente ja usa o e-mail.</summary>
	public async Task<bool> EmailJaExisteAsync(string codPessoaCliente, string email, int seqContato) =>
		await LerAsync<int>("CLI_CONTATO_EMAIL_EXISTE_GET", new { CodPessoaCliente = codPessoaCliente, Email = email, SeqContato = seqContato }) > 0;

	public Task InativarAsync(ContatoCliente contato) =>
		GravarContatoAsync("CLI_CONTATO_INATIVAR", contato.CodPessoaCliente, new { contato.CodPessoaCliente, contato.SeqContato });

	/// <summary>
	/// O cliente do Brasil so fecha pedido com um contato que receba copia do boleto ou do pedido e tenha telefone.
	/// </summary>
	public async Task<bool> ContatoPendenteAsync(string codPessoaCliente) =>
		await LerAsync<int>("CLI_QTD_ENDERECOS_EXTERIOR_GET", codPessoaCliente) == 0
		&& string.IsNullOrEmpty(await LerAsync<string>("CLI_CONTATO_COBRANCA_GET", codPessoaCliente));

	public Task<string?> BuscarEmailAsync(string codPessoaCliente) => LerAsync<string?>("CLI_EMAIL_GET", codPessoaCliente);

	/// <summary>Quem recebe copia do pedido, sem repetir endereco.</summary>
	public async Task<List<string>> BuscarEmailsCopiaPedidoAsync(string codPessoaCliente) =>
		(await ConsultarAsync<OpcaoFiltro>("CLI_EMAILS_COPIA_PEDIDO_GET", codPessoaCliente))
			.Select(e => e.Descricao).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

	/// <summary>O cliente volta para "em digitacao", para o cadastro ser transmitido de novo.</summary>
	public Task SalvarEmailAsync(string codPessoaCliente, string email) =>
		GravarAsync("CLI_EMAIL_UPDATE", new { Email = email, CodPessoaCliente = codPessoaCliente });

	/// <summary>Inclui o contato novo (SeqContato 0) ou altera o existente.</summary>
	public async Task SalvarAsync(string codPessoaCliente, ContatoCliente contato)
	{
		var novo = contato.SeqContato == 0;
		await GravarContatoAsync(novo ? "CLI_CAD_CONTATO_INSERT" : "CLI_CAD_CONTATO_UPDATE", codPessoaCliente, new
		{
			CodPessoaCliente = codPessoaCliente,
			SeqContato = novo ? await LerAsync<int>("CLI_PROXIMO_CONTATO_GET", codPessoaCliente) : contato.SeqContato,
			contato.Nome,
			contato.Cargo,
			contato.Email,
			DataNascimento = contato.DataNascimento.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
			contato.Telefone,
			CopiaPedido = contato.CopiaPedido ? 1 : 0,
			CopiaBoleto = contato.CopiaBoleto ? 1 : 0,
			AlertaPagamento = SimNao(contato.AlertaPagamento),
			AlertaVencimento = SimNao(contato.AlertaVencimento),
			RecebeMarketing = SimNao(contato.RecebeMarketing),
			CtrlDataOperacao = DateTime.Now.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
		});
	}

	private static string SimNao(bool valor) => valor ? "S" : "N";
}
