using PegadaMVM.Data;
using PegadaMVM.Data.Queries;

namespace PegadaMVM.Services;

/// <summary>Logo e fotos dos PDFs.</summary>
public class ImagensRelatorioService(DatabaseService databaseService, CatalogoService catalogoService, SessaoService sessaoService)
{
	private const string CodFotoLogo = "Logo";
	private const int FotosEmParalelo = 4;

	/// <summary>Le e reduz as fotos adiantado, algumas por vez, enquanto as paginas sao desenhadas.</summary>
	public Dictionary<string, Task<byte[]?>> LerFotos(IEnumerable<string?> codigos, int maiorLado)
	{
		var vagas = new SemaphoreSlim(FotosEmParalelo);
		return codigos
			.OfType<string>()
			.Distinct()
			.ToDictionary(codigo => codigo, codigo => Task.Run(() => LerAsync(codigo)));

		async Task<byte[]?> LerAsync(string codigo)
		{
			await vagas.WaitAsync();
			try
			{
				return await catalogoService.LerFotoAsync(codigo, maiorLado);
			}
			finally
			{
				vagas.Release();
			}
		}
	}

	public async Task<byte[]?> BuscarLogoAsync()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CAB_LOGO_MARCA_GET", "Query",
			new { CodFoto = CodFotoLogo, CodMarca = sessaoService.UsuarioLogado?.CodMarca ?? string.Empty });
		return await conexao.ExecuteScalarAsync<byte[]>(sql, parametros);
	}
}
