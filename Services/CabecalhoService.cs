using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>Dados que so o cabecalho usa: logo da marca e avisos de novidades.</summary>
public class CabecalhoService(DatabaseService databaseService)
{
	private const string CodFotoLogo = "LogoMarcaClara";

	/// <summary>Avisos de TBT_NOVIDADE ainda na vigencia.</summary>
	public async Task<List<Novidade>> BuscarNovidadesAsync()
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("NOV_NOVIDADES_GET", "Query");
		return await conexao.QueryAsync<Novidade>(sql, parametros);
	}

	/// <summary>Logo clara da marca do usuario; null quando a foto ainda nao foi sincronizada.</summary>
	public async Task<ImageSource?> BuscarLogoAsync(string? codMarca)
	{
		var conexao = await databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("CAB_LOGO_MARCA_GET", "Query", new { CodFoto = CodFotoLogo, CodMarca = codMarca ?? string.Empty });
		var bytes = await conexao.ExecuteScalarAsync<byte[]>(sql, parametros);
		return bytes is { Length: > 0 } ? ImageSource.FromStream(() => new MemoryStream(bytes)) : null;
	}
}
