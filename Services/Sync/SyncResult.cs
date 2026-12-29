namespace PegadaMVM.Services.Sync;

/// <summary>Opcoes do menu de sincronizacao que baixam alguma coisa (IMSyncOptions do PegadaIOS).</summary>
public enum OpcaoSincronizacao
{
	/// <summary>Tabelas de dados.</summary>
	Dados,

	/// <summary>So as fotos.</summary>
	Fotos,

	/// <summary>So os arquivos de marketing.</summary>
	Marketing,

	/// <summary>So as tabelas expressas (estoque da Pronta Entrega); nao conta como sincronizacao do usuario.</summary>
	DadosExpressa,

	/// <summary>Dados + fotos + marketing.</summary>
	Completa,
}

/// <summary>
/// O que ficou pendente numa sincronizacao que chegou ao fim. Falha que interrompe (rede, servidor
/// fora) nao vem aqui: sai como SyncException, e a data da ultima sincronizacao nao e gravada.
/// </summary>
public class SyncResult
{
	/// <summary>Tabelas de dados que nao fecharam; serao baixadas por completo na proxima sincronizacao.</summary>
	public List<string> TabelasPendentes { get; } = new();

	public List<string> ErrosFotos { get; } = new();

	public List<string> ErrosMarketing { get; } = new();
}
