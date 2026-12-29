using System.Globalization;
using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// A partir de que data cada tabela e pedida ao servidor (SincronizarDados do PegadaMV): tabela
/// generica usa a data da ultima sincronizacao do aparelho; as demais, a do usuario.
/// </summary>
public record DatasSincronizacao(string Generica, string Usuario, IReadOnlySet<string> TabelasPendentes)
{
	/// <summary>Data que faz o servidor mandar a tabela inteira.</summary>
	public const string CargaCompleta = "2000-01-01T00:00:00";

	/// <summary>TipoAcaoTabela das tabelas de carga completa: o servidor manda tudo e o que nao veio e apagado.</summary>
	public const string AcaoCargaCompleta = "CC";

	public string ParaTabela(SyncTableConfig tabela)
	{
		if (tabela.TipoAcaoTabela == AcaoCargaCompleta || TabelasPendentes.Contains(tabela.NomeTabela))
			return CargaCompleta;

		return tabela.IndGenerica == 1 ? Generica : Usuario;
	}

	public static string Formatar(DateTime data) => data.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

	/// <summary>
	/// BuscarDataServidor (PegadaMV): a data gravada volta 3 horas em relacao ao servidor, sem passar
	/// para o dia anterior, para a proxima sincronizacao pegar o que mudou durante esta.
	/// </summary>
	public static DateTime ParaGravar(DateTime dataServidor, DateTime agora)
	{
		var comMargem = dataServidor.AddHours(-3);
		return comMargem.Date >= agora.Date ? comMargem : agora.Date;
	}
}
