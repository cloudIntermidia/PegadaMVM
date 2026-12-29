using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;
using PegadaMVM.Services.Sync;
using SQLite;

namespace PegadaMVM.Services;

/// <summary>
/// Atendimentos do usuario (TBT_ATENDIMENTO + TBT_ATENDIMENTO_CLIENTE) - porte do AtendimentoRepository do
/// PegadaMV. IndAberto marca o atendimento em uso (um so); IndFechado, o que foi encerrado na lixeira.
/// </summary>
public class AtendimentoService
{
	private const string ChaveCodInstalacao = "CODINSTALACAO";
	private const string TipoCliente = "C";

	private readonly DatabaseService _databaseService;
	private readonly ParametroSincronizacaoStore _parametros;

	public AtendimentoService(DatabaseService databaseService, ParametroSincronizacaoStore parametros)
	{
		_databaseService = databaseService;
		_parametros = parametros;
	}

	/// <summary>Os favoritos de um atendimento foram apagados na Selecao de Atendimento (traz o CodAtendimento).</summary>
	public event Action<string>? FavoritosLimpos;

	/// <summary>Atendimentos nao encerrados do usuario - lista da Selecao de Atendimento.</summary>
	public Task<List<Atendimento>> BuscarAtendimentosAsync(Usuario usuario) => ConsultarAsync(usuario);

	/// <summary>O atendimento em uso na ultima vez que o app foi aberto.</summary>
	public async Task<Atendimento?> BuscarAtendimentoEmUsoAsync(Usuario usuario) =>
		(await ConsultarAsync(usuario, somenteAberto: true)).FirstOrDefault();

	private async Task<List<Atendimento>> ConsultarAsync(Usuario usuario, string codAtendimento = "-1", string codPessoaCliente = "-1", bool somenteAberto = false)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_ATENDIMENTOS_GET", "Query", new
		{
			usuario.CodUsuario,
			CodMarca = usuario.CodMarca ?? string.Empty,
			CodAtendimento = codAtendimento,
			CodPessoaCliente = codPessoaCliente,
			SomenteAberto = somenteAberto ? 1 : 0,
		});
		return await conexao.QueryAsync<Atendimento>(sql, parametros);
	}

	/// <summary>Passa a ser o atendimento em uso; os demais ficam guardados na lista.</summary>
	public async Task AtivarAsync(string codAtendimento)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_ATENDIMENTO_ATIVAR_UPDATE", "Command", new { CodAtendimento = codAtendimento });
		await conexao.ExecuteAsync(sql, parametros);
	}

	/// <summary>
	/// Abre o atendimento do cliente e o deixa em uso. Se ja houver um dele em andamento, volta para esse;
	/// o de grupo nao conta, embora tambem tenha uma linha para o cliente.
	/// </summary>
	public async Task<Atendimento> AbrirAtendimentoAsync(Cliente cliente, string codTabelaPreco, Usuario usuario)
	{
		var existente = (await ConsultarAsync(usuario, codPessoaCliente: cliente.CodPessoaCliente)).FirstOrDefault(a => !a.EhGrupo);
		var codAtendimento = existente?.CodAtendimento
			?? await GravarAsync(null, TipoCliente, cliente.RazaoSocial, codTabelaPreco, cliente.EnderecoPrincipalCompleto, [cliente], _ => cliente.RazaoSocial, usuario);

		return await AtivarERelerAsync(codAtendimento, usuario);
	}

	/// <summary>
	/// Abre o atendimento de um grupo (rede), com um registro por cliente liberado. Reabrir o mesmo grupo
	/// regrava a tabela de preco e a lista de clientes, como no PegadaIOS.
	/// </summary>
	public async Task<Atendimento> AbrirAtendimentoGrupoAsync(GrupoCliente grupo, IReadOnlyList<Cliente> clientesLiberados, string codTabelaPreco, Usuario usuario)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_ATENDIMENTO_GRUPO_GET", "Query", new
		{
			usuario.CodUsuario,
			CodMarca = usuario.CodMarca ?? string.Empty,
			grupo.CodGrupoCliente,
		});
		var existente = await conexao.ExecuteScalarAsync<string>(sql, parametros);

		var codAtendimento = await GravarAsync(existente, Atendimento.TipoGrupo, grupo.Descricao, codTabelaPreco, null, clientesLiberados,
			c => string.IsNullOrWhiteSpace(c.NomeFantasia) ? c.RazaoSocial : c.NomeFantasia, usuario);

		return await AtivarERelerAsync(codAtendimento, usuario);
	}

	private async Task<string> GravarAsync(string? codAtendimento, string tipo, string descricao, string codTabelaPreco, string? configuracao,
		IReadOnlyList<Cliente> clientes, Func<Cliente, string> apelido, Usuario usuario)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var codInstalacao = await _parametros.ObterValorAsync(ChaveCodInstalacao);
		if (string.IsNullOrEmpty(codInstalacao))
			codInstalacao = "1";

		if (string.IsNullOrEmpty(codAtendimento))
			codAtendimento = await ProximoCodigoAsync(conexao, usuario.CodUsuario, codInstalacao);

		var primeiro = clientes[0];
		var comandos = new List<(string Sql, object[] Parametros)>
		{
			ManagerQuery.MakeSql("ATD_ATENDIMENTO_INSERT", "Command", new
			{
				CodAtendimento = codAtendimento,
				CodInstalacao = codInstalacao,
				CodMarca = usuario.CodMarca ?? string.Empty,
				usuario.CodUsuario,
				Descricao = descricao,
				TipoClienteAtendimento = tipo,
				CodTabelaPreco = codTabelaPreco,
				ConfiguracaoAtendimento = configuracao,
				Markup = primeiro.PermiteAjustePreco && primeiro.Markup == 0 ? 1 : primeiro.Markup,
				IndAplicaMarkup = primeiro.PermiteAjustePreco ? 1 : 0,
				CtrlDataOperacao = DateTime.Now,
			}),
			ManagerQuery.MakeSql("ATD_ATENDIMENTO_CLIENTE_DELETE", "Command", new { CodAtendimento = codAtendimento }),
		};
		comandos.AddRange(clientes.Select(c => ManagerQuery.MakeSql("ATD_ATENDIMENTO_CLIENTE_APELIDO_INSERT", "Command", new
		{
			CodAtendimento = codAtendimento,
			c.CodPessoaCliente,
			Apelido = apelido(c),
		})));

		await ExecutarEmTransacaoAsync(conexao, comandos);
		return codAtendimento;
	}

	private async Task<Atendimento> AtivarERelerAsync(string codAtendimento, Usuario usuario)
	{
		await AtivarAsync(codAtendimento);
		return (await ConsultarAsync(usuario, codAtendimento)).First();
	}

	/// <summary>"usuario.instalacao.N": dois aparelhos do mesmo usuario nunca geram o mesmo codigo.</summary>
	private static async Task<string> ProximoCodigoAsync(SQLiteAsyncConnection conexao, int codUsuario, string codInstalacao)
	{
		var prefixo = $"{codUsuario}.{codInstalacao}.";
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_PROXIMO_NUMERO_GET", "Query", new { Prefixo = prefixo });
		return prefixo + await conexao.ExecuteScalarAsync<int>(sql, parametros);
	}

	private static Task ExecutarEmTransacaoAsync(SQLiteAsyncConnection conexao, IEnumerable<(string Sql, object[] Parametros)> comandos) =>
		conexao.RunInTransactionAsync(c =>
		{
			foreach (var (sql, parametros) in comandos)
				c.Execute(sql, parametros);
		});

	/// <summary>Encerra o atendimento. Devolve false, sem encerrar, se ainda houver carrinho em digitacao ou criticado.</summary>
	public async Task<bool> FecharAtendimentoAsync(string codAtendimento)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var filtro = new { CodAtendimento = codAtendimento };

		var (sql, parametros) = ManagerQuery.MakeSql("ATD_QTD_CARRINHOS_ABERTOS_GET", "Query", filtro);
		if (await conexao.ExecuteScalarAsync<int>(sql, parametros) > 0)
			return false;

		await ExecutarEmTransacaoAsync(conexao,
		[
			ManagerQuery.MakeSql("ATD_ATENDIMENTO_FECHAR_UPDATE", "Command", filtro),
			ManagerQuery.MakeSql("ATD_ATENDIMENTO_CLIENTE_DELETE", "Command", filtro),
		]);
		return true;
	}

	public async Task LimparFavoritosAsync(string codAtendimento)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_FAVORITOS_DELETE", "Command", new { CodAtendimento = codAtendimento });
		await conexao.ExecuteAsync(sql, parametros);
		FavoritosLimpos?.Invoke(codAtendimento);
	}

	/// <summary>
	/// runUpdateCarrinhosBugados (PegadaIOS): carrinho ainda em digitacao (1) que ja virou pedido no
	/// servidor passa para 98.
	/// </summary>
	public async Task AtualizarCarrinhosJaTransmitidosAsync()
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CAR_JA_TRANSMITIDOS_UPDATE", "Command");
		await conexao.ExecuteAsync(sql, parametros);
	}

	/// <summary>
	/// runAbreAtendimentoCarrinhosCriticados (PegadaIOS): carrinho criticado (99) cujo cliente nao esta
	/// em nenhum atendimento ganha um atendimento aberto e passa a apontar para ele. Como no PegadaMV,
	/// carrinhos do mesmo cliente dividem o atendimento (o iOS cria um por carrinho).
	/// </summary>
	public async Task AbrirAtendimentoCarrinhosCriticadosAsync(int codUsuario, string codMarca, string codInstalacao)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_CARRINHOS_CRITICADOS_SEM_ATENDIMENTO_GET", "Query", new { CodUsuario = codUsuario });
		var carrinhos = await conexao.QueryAsync<CarrinhoSemAtendimento>(sql, parametros);

		foreach (var doCliente in carrinhos.GroupBy(c => c.CodPessoaCliente))
		{
			var carrinho = doCliente.First();
			var codAtendimento = await ProximoCodigoAsync(conexao, codUsuario, codInstalacao);

			var razaoSocial = carrinho.RazaoSocial ?? string.Empty;
			var comandos = new List<(string Sql, object[] Parametros)>
			{
				ManagerQuery.MakeSql("ATD_ATENDIMENTO_CRITICADO_INSERT", "Command", new
				{
					CodAtendimento = codAtendimento,
					CodUsuario = codUsuario,
					CodMarca = codMarca,
					CodInstalacao = codInstalacao,
					Descricao = razaoSocial,
					carrinho.CodCondicaoPagamento,
					carrinho.CodTabelaPreco,
					carrinho.CodPessoaPreposto,
					carrinho.CodPessoaRepresentante,
					IndAplicaMarkup = carrinho.PermiteAjustePreco == 1 ? 1 : 0,
					CtrlDataOperacao = DateTime.Now,
				}),
				ManagerQuery.MakeSql("ATD_ATENDIMENTO_CLIENTE_APELIDO_INSERT", "Command", new
				{
					CodAtendimento = codAtendimento,
					carrinho.CodPessoaCliente,
					Apelido = string.IsNullOrWhiteSpace(carrinho.NomeFantasia) ? razaoSocial : carrinho.NomeFantasia,
				}),
			};
			comandos.AddRange(doCliente.Select(c =>
				ManagerQuery.MakeSql("CAR_ATENDIMENTO_UPDATE", "Command", new { CodAtendimento = codAtendimento, c.CodCarrinho })));

			await ExecutarEmTransacaoAsync(conexao, comandos);
		}
	}

	private class CarrinhoSemAtendimento
	{
		public string CodCarrinho { get; set; } = string.Empty;
		public string CodPessoaCliente { get; set; } = string.Empty;
		public string? CodPessoaPreposto { get; set; }
		public string? CodPessoaRepresentante { get; set; }
		public string? CodTabelaPreco { get; set; }
		public string? CodCondicaoPagamento { get; set; }
		public string? RazaoSocial { get; set; }
		public string? NomeFantasia { get; set; }
		public int PermiteAjustePreco { get; set; }
	}

	public async Task<bool> EhFavoritoAsync(string codAtendimento, string codProduto)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_FAVORITO_EXISTE_GET", "Query", new { CodAtendimento = codAtendimento, CodProduto = codProduto });
		int existe = await conexao.ExecuteScalarAsync<int>(sql, parametros);
		return existe > 0;
	}

	/// <summary>Favoritar/desfavoritar um produto dentro do atendimento atual (TBT_ITEM_ATENDIMENTO) - estrela do Detalhe do Produto. Retorna o novo estado.</summary>
	public async Task<bool> AlternarFavoritoAsync(string codAtendimento, string codProduto)
	{
		var conexao = await _databaseService.ObterConexaoAsync();

		if (await EhFavoritoAsync(codAtendimento, codProduto))
		{
			var (sqlDelete, parametrosDelete) = ManagerQuery.MakeSql("ATD_ITEM_ATENDIMENTO_DELETE", "Command", new { CodAtendimento = codAtendimento, CodProduto = codProduto });
			await conexao.ExecuteAsync(sqlDelete, parametrosDelete);
			return false;
		}

		var (sqlInsert, parametrosInsert) = ManagerQuery.MakeSql("ATD_ITEM_ATENDIMENTO_INSERT", "Command", new
		{
			CodAtendimento = codAtendimento,
			CodProduto = codProduto,
			CtrlDataOperacao = DateTime.Now,
		});
		await conexao.ExecuteAsync(sqlInsert, parametrosInsert);
		return true;
	}

	/// <summary>Modelos com pelo menos uma cor favoritada no atendimento - estrela cheia no card do Catalogo.</summary>
	public async Task<HashSet<string>> BuscarModelosFavoritosAsync(string codAtendimento)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_MODELOS_FAVORITOS_GET", "Query", new { CodAtendimento = codAtendimento });
		return (await conexao.QueryScalarsAsync<string>(sql, parametros)).ToHashSet();
	}

	/// <summary>Estrela do card do Catalogo: marca ou desmarca todas as cores do modelo.</summary>
	public async Task MarcarModeloFavoritoAsync(string codAtendimento, string codModelo, bool favorito)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql(
			favorito ? "ATD_MODELO_FAVORITO_INSERT" : "ATD_MODELO_FAVORITO_DELETE",
			"Command",
			new { CodAtendimento = codAtendimento, CodModelo = codModelo, CtrlDataOperacao = DateTime.Now });
		await conexao.ExecuteAsync(sql, parametros);
	}

	public async Task AtualizarTabelaPrecoAsync(string codAtendimento, string codTabelaPreco)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("ATD_TABELA_PRECO_UPDATE", "Command", new { CodAtendimento = codAtendimento, CodTabelaPreco = codTabelaPreco });
		await conexao.ExecuteAsync(sql, parametros);
	}
}
