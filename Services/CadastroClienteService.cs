using System.Globalization;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>Combos e gravacao do cadastro de cliente - porte do ClienteRepository e do ContatoRepository do PegadaMV.</summary>
public class CadastroClienteService
{
	public const string CodPaisBrasil = "1";
	private const string FormatoData = "yyyy-MM-ddTHH:mm:ss";
	private const string ChaveCodInstalacao = "CODINSTALACAO";

	private readonly DatabaseService _databaseService;
	private readonly ParametroSincronizacaoStore _parametros;
	private readonly ClienteService _clienteService;

	public CadastroClienteService(DatabaseService databaseService, ParametroSincronizacaoStore parametros, ClienteService clienteService)
	{
		_databaseService = databaseService;
		_parametros = parametros;
		_clienteService = clienteService;
	}

	private async Task<List<OpcaoFiltro>> BuscarOpcoesAsync(string consulta, object? filtro = null)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql(consulta, "Query", filtro);
		return await conexao.QueryAsync<OpcaoFiltro>(sql, parametros);
	}

	public Task<List<OpcaoFiltro>> BuscarRepresentantesAsync(Usuario usuario) =>
		BuscarOpcoesAsync("CLI_CAD_REPRESENTANTES_GET", new { usuario.CodPessoa, usuario.CodTipoPessoa });

	public Task<List<OpcaoFiltro>> BuscarGruposAsync(Usuario usuario) =>
		BuscarOpcoesAsync("CLI_CAD_GRUPOS_GET", new { usuario.CodPessoa, usuario.CodTipoPessoa });

	/// <summary>As condicoes sao as do representante, inclusive quando quem cadastra e o preposto dele.</summary>
	public Task<List<OpcaoFiltro>> BuscarCondicoesPagamentoAsync(Usuario usuario) =>
		BuscarOpcoesAsync("CLI_CAD_CONDICOES_PAGAMENTO_GET", new { CodPessoa = CodRepresentante(usuario) });

	public Task<List<OpcaoFiltro>> BuscarClassesRiscoAsync() => BuscarOpcoesAsync("CLI_CAD_CLASSE_RISCO_GET");

	public Task<List<OpcaoFiltro>> BuscarPaisesAsync() => BuscarOpcoesAsync("CLI_CAD_PAISES_GET");

	public Task<List<OpcaoFiltro>> BuscarCargosAsync() => BuscarOpcoesAsync("CLI_CAD_CARGOS_GET");

	public async Task<List<OpcaoFiltro>> BuscarUfsAsync(string codPais) => codPais == CodPaisBrasil
		? _clienteService.ObterUFs().Where(uf => !uf.EhTodos).ToList()
		: await BuscarOpcoesAsync("CLI_CAD_UFS_GET", new { CodPais = codPais });

	/// <param name="uf">Sigla no Brasil; nos outros paises, a descricao do estado.</param>
	public Task<List<OpcaoFiltro>> BuscarMunicipiosAsync(string uf, string codPais) =>
		BuscarOpcoesAsync("CLI_CAD_MUNICIPIOS_GET", new { Uf = uf, CodPais = codPais });

	/// <summary>Codigo e razao social do cliente com este CNPJ, ou null.</summary>
	public async Task<OpcaoFiltro?> BuscarPorCnpjAsync(string cnpj) =>
		(await BuscarOpcoesAsync("CLI_CAD_CLIENTE_POR_CNPJ_GET", new { Cnpj = cnpj })).FirstOrDefault();

	/// <summary>CNPJ (Codigo) e razao social (Descricao) de um cliente, ou null.</summary>
	public async Task<OpcaoFiltro?> BuscarCnpjRazaoAsync(string codPessoaCliente) =>
		(await BuscarOpcoesAsync("CLI_CAD_CNPJ_RAZAO_GET", new { CodPessoaCliente = codPessoaCliente })).FirstOrDefault();

	/// <summary>Sem o parametro o cadastro fica liberado.</summary>
	public async Task<bool> MantemCadastroAsync()
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, _) = ManagerQuery.MakeSql("CLI_MANTEM_CADASTRO_GET", "Query");
		return await conexao.ExecuteScalarAsync<string?>(sql) is null or "" or "S";
	}

	/// <summary>O cliente com os enderecos, ou null se ele nao existir mais.</summary>
	public async Task<FichaCliente?> BuscarFichaAsync(string codPessoaCliente, Usuario usuario)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CLI_CADASTRO_GET", "Query",
			new { CodPessoaCliente = codPessoaCliente, usuario.CodPessoa, usuario.CodTipoPessoa, usuario.CodMarca });
		var ficha = (await conexao.QueryAsync<FichaCliente>(sql, parametros)).FirstOrDefault();
		if (ficha is null)
			return null;

		ficha.Principal = await BuscarEnderecoAsync(codPessoaCliente, false);
		ficha.Cobranca = await BuscarEnderecoAsync(codPessoaCliente, true);
		if (!string.IsNullOrEmpty(ficha.CodClienteEntrega))
			ficha.Entrega = await BuscarEnderecoAsync(ficha.CodClienteEntrega, false);
		return ficha;
	}

	private async Task<EnderecoFicha?> BuscarEnderecoAsync(string codPessoaCliente, bool cobranca)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CLI_CADASTRO_ENDERECO_GET", "Query", new { CodPessoaCliente = codPessoaCliente, Cobranca = cobranca ? 1 : 0 });
		return (await conexao.QueryAsync<EnderecoFicha>(sql, parametros)).FirstOrDefault();
	}

	private static string? CodRepresentante(Usuario usuario) =>
		usuario.CodTipoPessoa == "3" ? usuario.CodRepresentantePreposto : usuario.CodPessoa;

	/// <summary>
	/// Grava o cliente em digitacao (situacao 50) com o endereco, a marca e os contatos, tudo ou nada. O codigo e
	/// "usuario.instalacao.N", para nao repetir o de outro aparelho; o definitivo vem do ERP. Devolve o codigo.
	/// </summary>
	public async Task<string> CriarAsync(CadastroCliente cliente, IReadOnlyList<ContatoCliente> contatos, Usuario usuario)
	{
		var prefixo = $"{usuario.CodUsuario}.{await _parametros.ObterValorAsync(ChaveCodInstalacao)}.";
		var agora = DateTime.Now.ToString(FormatoData, CultureInfo.InvariantCulture);
		var codigo = string.Empty;

		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.RunInTransactionAsync(c =>
		{
			void Gravar(string comando, object valores)
			{
				var (sql, parametros) = ManagerQuery.MakeSql(comando, "Command", valores);
				c.Execute(sql, parametros);
			}

			var (sqlNumero, parametrosNumero) = ManagerQuery.MakeSql("CLI_CAD_PROXIMO_NUMERO_GET", "Query", new { Prefixo = prefixo });
			codigo = prefixo + c.ExecuteScalar<int>(sqlNumero, parametrosNumero);

			Gravar("CLI_CAD_PESSOA_INSERT", new { CodPessoaCliente = codigo, cliente.RazaoSocial, cliente.EmailNFE });
			Gravar("CLI_CAD_CLIENTE_INSERT", new
			{
				CodPessoaCliente = codigo,
				cliente.RazaoSocial,
				cliente.NomeFantasia,
				Cnpj = CnpjHelper.Limpar(cliente.Cnpj),
				cliente.CodGrupoCliente,
				cliente.EmailNFE,
				cliente.Telefone,
				cliente.InscricaoEstadual,
				DataCadastro = agora,
				cliente.CodClasseRisco,
				IndFatParcial = cliente.AceitaFaturamentoParcial ? 1 : 0,
				IndFatAntecipado = cliente.AceitaFaturamentoAntecipado ? 1 : 0,
				cliente.CodCondicaoPagamento,
				cliente.CodClienteCobranca,
				cliente.CodPais,
				cliente.Suframa,
				DataValidadeSuframa = cliente.DataValidadeSuframa?.ToString(FormatoData, CultureInfo.InvariantCulture),
				cliente.CodigoBanco,
				cliente.NomeBanco,
				cliente.CodigoAgencia,
				cliente.DigitoAgencia,
				cliente.ContaCorrente,
				cliente.DigitoConta,
				cliente.NomeTitularConta,
				cliente.TipoChavePix,
				cliente.ChavePix,
				cliente.Homepage,
				IndFaturaContaOrdem = cliente.FaturaContaOrdem ? "1" : "0",
			});
			Gravar("CLI_CAD_MARCA_INSERT", new
			{
				usuario.CodMarca,
				CodPessoaCliente = codigo,
				CodPessoaRepresentante = CodRepresentante(usuario),
				cliente.CodPessoaVendedor,
			});

			// O PegadaMV grava sempre os dois: o de cobranca fica em branco ate o ERP preencher.
			GravarEndereco(1, cliente);
			GravarEndereco(2, new CadastroCliente());

			for (var i = 0; i < contatos.Count; i++)
			{
				var contato = contatos[i];
				Gravar("CLI_CAD_CONTATO_INSERT", new
				{
					CodPessoaCliente = codigo,
					SeqContato = i + 1,
					contato.Nome,
					contato.Cargo,
					contato.Email,
					DataNascimento = contato.DataNascimento.ToString(FormatoData, CultureInfo.InvariantCulture),
					contato.Telefone,
					CopiaPedido = contato.CopiaPedido ? 1 : 0,
					CopiaBoleto = contato.CopiaBoleto ? 1 : 0,
					AlertaPagamento = SimNao(contato.AlertaPagamento),
					AlertaVencimento = SimNao(contato.AlertaVencimento),
					RecebeMarketing = SimNao(contato.RecebeMarketing),
					CtrlDataOperacao = agora,
				});
			}

			void GravarEndereco(int sequencia, CadastroCliente endereco) => Gravar("CLI_CAD_ENDERECO_INSERT", new
			{
				CodPessoaCliente = codigo,
				SeqEndereco = sequencia,
				UF = endereco.Uf,
				endereco.Cidade,
				endereco.Endereco,
				endereco.Numero,
				endereco.Complemento,
				endereco.Bairro,
				endereco.Telefone,
				CEP = endereco.Cep,
				IndPrincipal = sequencia == 1 ? 1 : 0,
				IndCobranca = sequencia == 2 ? 1 : 0,
			});
		});

		return codigo;
	}

	/// <summary>Grava so o que o formulario deixa alterar num cliente que ja existe, e o devolve para "em digitacao".</summary>
	public async Task AlterarAsync(string codPessoaCliente, CadastroCliente cliente)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.RunInTransactionAsync(c =>
		{
			int Gravar(string comando, object valores)
			{
				var (sql, parametros) = ManagerQuery.MakeSql(comando, "Command", valores);
				return c.Execute(sql, parametros);
			}

			Gravar("CLI_CAD_EDICAO_PESSOA_UPDATE", new { CodPessoaCliente = codPessoaCliente, cliente.EmailNFE });
			Gravar("CLI_CAD_EDICAO_CLIENTE_UPDATE", new
			{
				CodPessoaCliente = codPessoaCliente,
				cliente.NomeFantasia,
				cliente.EmailNFE,
				cliente.Telefone,
				cliente.Fax,
				IndFatAntecipado = cliente.AceitaFaturamentoAntecipado ? 1 : 0,
				IndFatParcial = cliente.AceitaFaturamentoParcial ? 1 : 0,
				cliente.CodCondicaoPagamento,
				cliente.CodigoBanco,
				cliente.NomeBanco,
				cliente.CodigoAgencia,
				cliente.DigitoAgencia,
				cliente.ContaCorrente,
				cliente.DigitoConta,
				cliente.NomeTitularConta,
				cliente.TipoChavePix,
				cliente.ChavePix,
			});

			var endereco = new { CodPessoaCliente = codPessoaCliente, UF = cliente.Uf, cliente.Cidade, cliente.Telefone, cliente.Fax };
			if (Gravar("CLI_CAD_EDICAO_ENDERECO_UPDATE", endereco) == 0)
			{
				Gravar("CLI_CAD_ENDERECO_INSERT", new
				{
					CodPessoaCliente = codPessoaCliente,
					SeqEndereco = 1,
					UF = cliente.Uf,
					cliente.Cidade,
					Endereco = (string?)null,
					Numero = (string?)null,
					Complemento = (string?)null,
					Bairro = (string?)null,
					cliente.Telefone,
					CEP = (string?)null,
					IndPrincipal = 1,
					IndCobranca = 0,
				});
			}
		});
	}

	private static string SimNao(bool valor) => valor ? "S" : "N";
}
