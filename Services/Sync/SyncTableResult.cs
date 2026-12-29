using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>Resultado da sincronizacao de uma unica tabela.</summary>
public class SyncTableResult
{
	public SyncTableConfig Tabela { get; }
	public int LinhasSincronizadas { get; }
	public bool TeveDados { get; }

	private SyncTableResult(SyncTableConfig tabela, int linhasSincronizadas, bool teveDados)
	{
		Tabela = tabela;
		LinhasSincronizadas = linhasSincronizadas;
		TeveDados = teveDados;
	}

	public static SyncTableResult Concluida(SyncTableConfig tabela, int linhas) =>
		new(tabela, linhas, teveDados: linhas > 0);

	public static SyncTableResult SemAlteracoes(SyncTableConfig tabela) =>
		new(tabela, 0, teveDados: false);
}
