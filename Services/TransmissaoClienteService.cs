using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services;

/// <summary>
/// Envio dos cadastros de cliente em digitacao (TransmissaoClienteService do PegadaMV). O servidor espera o JSON
/// do PegadaIOS ao pe da letra, inclusive "IncricaoEstadual", Custom2 e Custom3.
/// </summary>
public class TransmissaoClienteService
{
	private const string ChaveUploadUrl = "UPLOADURL";
	private const string CodigoCnpjJaCadastrado = "ITM002";
	private const string TipoPessoaRepresentante = "2";

	private static readonly JsonSerializerOptions OpcoesJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	private static readonly string[] FormatosData =
	[
		"yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss.fff", "yyyy-MM-dd HH:mm:ss.fff",
		"yyyy-MM-dd", "dd/MM/yyyy", "dd/MM/yyyy HH:mm:ss",
	];

	private readonly DatabaseService _databaseService;
	private readonly ParametroSincronizacaoStore _parametros;
	private readonly SyncApiClient _syncApiClient;

	public TransmissaoClienteService(DatabaseService databaseService, ParametroSincronizacaoStore parametros, SyncApiClient syncApiClient)
	{
		_databaseService = databaseService;
		_parametros = parametros;
		_syncApiClient = syncApiClient;
	}

	private static string T(string chave) => Traducao.Instancia[chave];

	private async Task<List<TLinha>> ConsultarAsync<TLinha>(string consulta, object? filtro = null) where TLinha : new()
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql(consulta, "Query", filtro);
		return await conexao.QueryAsync<TLinha>(sql, parametros);
	}

	/// <summary>Codigo e razao social dos cadastros ainda nao enviados.</summary>
	public Task<List<OpcaoFiltro>> BuscarPendentesAsync() => ConsultarAsync<OpcaoFiltro>("CLI_TRANS_PENDENTES_GET");

	/// <summary>
	/// Antes de transmitir: apaga o cadastro em digitacao sem endereco e da a marca do usuario a quem ficou sem
	/// nenhuma. Uma falha aqui nao impede a transmissao.
	/// </summary>
	public async Task PrepararAsync(Usuario usuario)
	{
		await TentarAsync("CLI_TRANS_SEM_ENDERECO_DELETE", new { });

		foreach (var cliente in await ConsultarAsync<OpcaoFiltro>("CLI_TRANS_SEM_MARCA_GET"))
		{
			var representante = usuario.CodPessoa;
			var vendedor = usuario.CodPessoa;
			if (usuario.CodTipoPessoa == TipoPessoaRepresentante)
			{
				var prepostos = await ConsultarAsync<OpcaoFiltro>("CLI_TRANS_PRIMEIRO_PREPOSTO_GET", new { usuario.CodPessoa });
				if (prepostos.Count == 0)
					continue;
				vendedor = prepostos[0].Codigo;
			}
			else
			{
				representante = usuario.CodRepresentantePreposto;
			}

			await TentarAsync("CLI_TRANS_MARCA_INSERT", new
			{
				CodPessoaCliente = cliente.Codigo,
				CodPessoaRepresentante = representante,
				CodPessoaVendedor = vendedor,
			});
		}
	}

	private async Task TentarAsync(string comando, object valores)
	{
		try
		{
			var conexao = await _databaseService.ObterConexaoAsync();
			var (sql, parametros) = ManagerQuery.MakeSql(comando, "Command", valores);
			await conexao.ExecuteAsync(sql, parametros);
		}
		catch (Exception ex)
		{
			LogTransmissao.RegistrarErro(comando, ex);
		}
	}

	/// <summary>
	/// Envia um a um e para no primeiro erro, lancando a mensagem para a tela; os ja aceitos continuam enviados.
	/// Devolve a mensagem de sucesso.
	/// </summary>
	public async Task<string> TransmitirAsync(IEnumerable<OpcaoFiltro> clientes)
	{
		var enviados = string.Empty;
		foreach (var cliente in clientes)
		{
			var retorno = await EnviarAsync(cliente.Codigo);
			if (!retorno.Sucesso)
			{
				throw new TransmissaoClienteException(retorno.CodMensagem == CodigoCnpjJaCadastrado
					? T("PegCadClienteClienteJaExiste")
					: $"{T("PegCadClienteProblemaTransCliente")} {retorno.Codigo}  \n{retorno.Excecao}");
			}

			await GravarEnviadoAsync(cliente.Codigo, retorno.Codigo);
			enviados += $"\n{cliente.Descricao}";
		}

		return $"{T("PegCadClienteTransClienteList")}\n{T("PegCadClienteTransClienteList2")}\n{enviados}";
	}

	private async Task<RetornoEnvio> EnviarAsync(string codPessoaCliente)
	{
		try
		{
			var json = await MontarJsonAsync(codPessoaCliente);
			var urlEnvio = await _parametros.ObterValorAsync(ChaveUploadUrl);

			LogTransmissao.Registrar($"TransmitirCliente: {codPessoaCliente} JSON {json}");
			var retorno = await _syncApiClient.EnviarClienteAsync(urlEnvio ?? string.Empty, json);
			LogTransmissao.Registrar($"TransmitirCliente: {codPessoaCliente} retorno {retorno}");
			return retorno;
		}
		catch (Exception ex)
		{
			LogTransmissao.RegistrarErro($"TransmitirCliente: {codPessoaCliente}", ex);
			throw new TransmissaoClienteException(T("PegCadClienteNaoFoiPossivelTransmitir"));
		}
	}

	private async Task GravarEnviadoAsync(string codPessoaCliente, string? codPessoaErp)
	{
		var valores = new { CodPessoaCliente = codPessoaCliente, CodPessoaERP = codPessoaErp };
		var (sqlPessoa, parametrosPessoa) = ManagerQuery.MakeSql("CLI_TRANS_PESSOA_UPDATE", "Command", valores);
		var (sqlCliente, parametrosCliente) = ManagerQuery.MakeSql("CLI_TRANS_CLIENTE_UPDATE", "Command", valores);

		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.RunInTransactionAsync(c =>
		{
			c.Execute(sqlPessoa, parametrosPessoa);
			c.Execute(sqlCliente, parametrosCliente);
		});
	}

	// ------------------------------------------------------------------ JSON do PutCliente

	private async Task<string> MontarJsonAsync(string codPessoaCliente)
	{
		var filtro = new { CodPessoaCliente = codPessoaCliente };
		var c = (await ConsultarAsync<LinhaCliente>("CLI_TRANS_CLIENTE_GET", filtro)).FirstOrDefault()
			?? throw new InvalidOperationException(string.Format(T("ClienteMsgNaoEncontradoTransmissao"), codPessoaCliente));

		var cliente = new Dictionary<string, object?>
		{
			["ImportadoERP"] = 0,
			["CodPessoaCliente"] = c.CodPessoaCliente,
			["RazaoSocial"] = Texto(c.RazaoSocial),
		};
		Opcional(cliente, "NomeFantasia", c.NomeFantasia);
		cliente["CNPJ"] = Texto(c.CNPJ);
		Opcional(cliente, "CodGrupoCliente", c.CodGrupoCliente);
		cliente["IndFatParcial"] = Inteiro(c.IndFatParcial);
		cliente["Custom3"] = Inteiro(c.IndFatAntecipado);
		Opcional(cliente, "CodClasseRisco", c.CodClasseRisco);
		Opcional(cliente, "Custom2", c.CodCondicaoPagamento);
		cliente["CodSituacaoCliente"] = "51";
		Opcional(cliente, "CodCategoriaCliente", c.CodCategoriaCliente);
		Opcional(cliente, "DiasFatAntecipado", c.DiasFatAntecipado);
		Opcional(cliente, "Email", string.IsNullOrWhiteSpace(c.Email) ? c.EmailNFE : c.Email);
		Opcional(cliente, "DataEmissao", DataUtc(c.DataCadastro));
		Opcional(cliente, "EmailNFE", c.EmailNFE);
		Opcional(cliente, "IncricaoEstadual", c.InscricaoEstadual);
		Opcional(cliente, "CodCondicaoPagamento", c.CodCondicaoPagamento);
		if (Inteiro(c.IndFatAntecipado) != "0")
			cliente["IndFatAntecipado"] = Inteiro(c.IndFatAntecipado);
		Opcional(cliente, "Telefone", c.Telefone1);
		Opcional(cliente, "Fax", c.Telefone2);
		Opcional(cliente, "Contato", c.Contato);
		Opcional(cliente, "Suframa", c.Suframa);
		Opcional(cliente, "CodPais", c.CodPais);
		Opcional(cliente, "CodigoBanco", c.CodigoBanco);
		Opcional(cliente, "CodigoAgencia", c.CodigoAgencia);
		Opcional(cliente, "DigitoAgencia", c.DigitoAgencia);
		Opcional(cliente, "ContaCorrente", c.ContaCorrente);
		Opcional(cliente, "DigitoConta", c.DigitoConta);
		Opcional(cliente, "NomeTitularConta", c.NomeTitularConta);
		Opcional(cliente, "NomeBanco", c.NomeBanco);
		Opcional(cliente, "TipoChavePix", c.TipoChavePix);
		Opcional(cliente, "ChavePix", c.ChavePix);
		Opcional(cliente, "DataValidadeSuframa", DataUtc(c.DataValidadeSuframa));
		cliente["ENDERECOS"] = (await ConsultarAsync<LinhaEndereco>("CLI_TRANS_ENDERECO_GET", filtro)).Select(MontarEndereco).ToList();

		var pessoa = new Dictionary<string, object?>
		{
			["CodPessoa"] = c.CodPessoaCliente,
			["Nome"] = Texto(c.Nome),
			["CodTipoPessoa"] = Texto(c.CodTipoPessoa),
			["CodPessoaAFV"] = string.IsNullOrEmpty(c.CodPessoaAFV) ? c.CodPessoaCliente : c.CodPessoaAFV,
			["IndAtivo"] = 1,
			["ImportadoERP"] = c.IdPessoa > 0 ? 2 : 0,
			["CLIENTE"] = cliente,
			["CONTATO"] = (await ConsultarAsync<LinhaContato>("CLI_TRANS_CONTATOS_GET", filtro)).Select(MontarContato).ToList(),
			["REFERENCIA"] = Array.Empty<object>(),
		};

		// Vai uma marca so: a ultima, como no PegadaIOS.
		if ((await ConsultarAsync<LinhaMarca>("CLI_TRANS_MARCAS_GET", filtro)).LastOrDefault() is { } marca)
		{
			// "Representante" leva o vendedor, e "Gerente", o representante.
			pessoa["REPRESENTANTE"] = new Dictionary<string, object?>
			{
				["CodMarca"] = Texto(marca.CodMarca),
				["CodPessoaCliente"] = Texto(marca.CodPessoaCliente),
				["CodPessoaRepresentante"] = Texto(marca.CodPessoaVendedor),
				["CodPessoaGerente"] = marca.CodPessoaRepresentante,
				["CodPessoaPreposto"] = Texto(marca.CodPessoaVendedor),
				["IndBloqueioPedido"] = marca.IndBloqueioPedido,
			};
		}

		return JsonSerializer.Serialize(new Dictionary<string, object?> { ["PESSOA"] = pessoa }, OpcoesJson);
	}

	private static Dictionary<string, object?> MontarEndereco(LinhaEndereco e)
	{
		var endereco = new Dictionary<string, object?>
		{
			["CodPessoaCliente"] = Texto(e.CodPessoaCliente),
			["SeqEndereco"] = e.SeqEndereco,
		};
		Opcional(endereco, "UF", e.UF);
		Opcional(endereco, "Cidade", e.Cidade);
		Opcional(endereco, "Endereco", e.Endereco);
		Opcional(endereco, "Numero", e.Numero?.Split('.')[0]);
		Opcional(endereco, "Complemento", e.Complemento);
		Opcional(endereco, "Bairro", e.Bairro);
		Opcional(endereco, "Cep", CepNumerico(e.CEP));
		Opcional(endereco, "CodMunicipio", e.CodMunicipio);
		endereco["IndPrincipal"] = 0;
		endereco["IndEntrega"] = 0;
		endereco["IndCobranca"] = 0;
		return endereco;
	}

	private static Dictionary<string, object?> MontarContato(LinhaContato c)
	{
		var contato = new Dictionary<string, object?> { ["CodPessoaCliente"] = Texto(c.CodPessoaCliente) };
		Opcional(contato, "Nome", c.Nome);
		Opcional(contato, "Cargo", c.Cargo);
		Opcional(contato, "Email", c.Email);
		Opcional(contato, "DataNascimento", DataUtc(c.DataNascimento));
		if (c.SeqContato != 0)
			contato["SeqContato"] = c.SeqContato.ToString(CultureInfo.InvariantCulture);
		Opcional(contato, "Telefone", c.Telefone);
		contato["IndExcluido"] = c.IndExcluido.ToString(CultureInfo.InvariantCulture);
		contato["CopiaPedido"] = c.CopiaPedido == 1 ? "1" : "0";
		contato["CopiaBoleto"] = c.CopiaBoleto == 1 ? "1" : "0";
		contato["ImportadoERP"] = c.ID == 0 ? 0 : c.IndEditado == 1 ? 2 : 1;
		Opcional(contato, "AlertaPagamento", c.AlertaPagamento);
		Opcional(contato, "AlertaVencimento", c.AlertaVencimento);
		Opcional(contato, "RecebeMarketing", c.RecebeMarketing);
		return contato;
	}

	/// <summary>Campo obrigatorio sem valor vai como "(null)", texto que o PegadaIOS manda.</summary>
	private static string Texto(string? valor) => valor ?? "(null)";

	/// <summary>So o nulo fica de fora; texto vazio vai.</summary>
	private static void Opcional(Dictionary<string, object?> destino, string chave, string? valor)
	{
		if (valor is not null)
			destino[chave] = valor;
	}

	private static string Inteiro(string? valor) =>
		(int.TryParse(valor?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var numero) ? numero : 0).ToString(CultureInfo.InvariantCulture);

	/// <summary>O servidor le o CEP como numero: sem mascara e sem zeros a esquerda.</summary>
	private static string? CepNumerico(string? cep)
	{
		var digitos = string.Concat((cep ?? string.Empty).Replace(".", "").Replace("-", "").Trim().TakeWhile(char.IsAsciiDigit));
		return int.TryParse(digitos, NumberStyles.None, CultureInfo.InvariantCulture, out var numero) && numero != 0
			? numero.ToString(CultureInfo.InvariantCulture)
			: null;
	}

	private static string? DataUtc(string? valor) =>
		DateTime.TryParseExact(valor?.Trim(), FormatosData, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var data)
			? data.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " +0000"
			: null;

	private class LinhaCliente
	{
		public string? Nome { get; set; }
		public string? CodTipoPessoa { get; set; }
		public string? CodPessoaAFV { get; set; }
		public long IdPessoa { get; set; }
		public string CodPessoaCliente { get; set; } = string.Empty;
		public string? RazaoSocial { get; set; }
		public string? NomeFantasia { get; set; }
		public string? CNPJ { get; set; }
		public string? CodGrupoCliente { get; set; }
		public string? CodCategoriaCliente { get; set; }
		public string? Contato { get; set; }
		public string? Telefone1 { get; set; }
		public string? Telefone2 { get; set; }
		public string? Email { get; set; }
		public string? EmailNFE { get; set; }
		public string? InscricaoEstadual { get; set; }
		public string? IndFatAntecipado { get; set; }
		public string? IndFatParcial { get; set; }
		public string? Suframa { get; set; }
		public string? DataValidadeSuframa { get; set; }
		public string? DiasFatAntecipado { get; set; }
		public string? CodClasseRisco { get; set; }
		public string? CodCondicaoPagamento { get; set; }
		public string? DataCadastro { get; set; }
		public string? CodPais { get; set; }
		public string? CodigoBanco { get; set; }
		public string? CodigoAgencia { get; set; }
		public string? DigitoAgencia { get; set; }
		public string? ContaCorrente { get; set; }
		public string? DigitoConta { get; set; }
		public string? NomeTitularConta { get; set; }
		public string? NomeBanco { get; set; }
		public string? TipoChavePix { get; set; }
		public string? ChavePix { get; set; }
	}

	private class LinhaEndereco
	{
		public string? CodPessoaCliente { get; set; }
		public int SeqEndereco { get; set; }
		public string? UF { get; set; }
		public string? Cidade { get; set; }
		public string? Endereco { get; set; }
		public string? Numero { get; set; }
		public string? Complemento { get; set; }
		public string? Bairro { get; set; }
		public string? CEP { get; set; }
		public string? CodMunicipio { get; set; }
	}

	private class LinhaContato
	{
		public string? CodPessoaCliente { get; set; }
		public int SeqContato { get; set; }
		public string? Nome { get; set; }
		public string? Cargo { get; set; }
		public string? Email { get; set; }
		public string? DataNascimento { get; set; }
		public string? Telefone { get; set; }
		public int CopiaPedido { get; set; }
		public int CopiaBoleto { get; set; }
		public long ID { get; set; }
		public int IndExcluido { get; set; }
		public int IndEditado { get; set; }
		public string? AlertaPagamento { get; set; }
		public string? AlertaVencimento { get; set; }
		public string? RecebeMarketing { get; set; }
	}

	private class LinhaMarca
	{
		public string? CodMarca { get; set; }
		public string? CodPessoaCliente { get; set; }
		public string? CodPessoaRepresentante { get; set; }
		public string? CodPessoaVendedor { get; set; }
		public int IndBloqueioPedido { get; set; }
	}
}

/// <summary>Mensagem pronta para a tela: o envio foi recusado ou nao chegou ao servidor.</summary>
public class TransmissaoClienteException(string mensagem) : Exception(mensagem);
