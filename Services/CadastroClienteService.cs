using System.Globalization;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;

namespace PegadaMVM.Services;

/// <summary>Combos e gravacao do cadastro de cliente novo - porte do ClienteRepository e do ContatoRepository do PegadaMV.</summary>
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

	private static string SimNao(bool valor) => valor ? "S" : "N";
}
