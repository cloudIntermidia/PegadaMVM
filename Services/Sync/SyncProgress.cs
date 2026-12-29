namespace PegadaMVM.Services.Sync;

/// <summary>
/// Progresso reportado para a tela: bloco atual da tabela ("Sincronizando") e quantas tabelas ja
/// terminaram, somando dados e fotos ("Completa"). No Marketing as duas barras contam arquivos.
/// </summary>
public record SyncProgress(string Tabela, int BlocoAtual, int BlocosTotal, int TabelasConcluidas = 0, int TabelasTotal = 0, bool Marketing = false);

/// <summary>
/// Completa o progresso de cada tabela com o total da sincronizacao. As tabelas baixam em paralelo,
/// entao o total anda por tabela concluida, e nao pela posicao da tabela na lista como no PegadaMV.
/// </summary>
public class SyncProgressoGeral(IProgress<SyncProgress>? destino, int tabelasTotal) : IProgress<SyncProgress>
{
	private int _concluidas;

	public void Report(SyncProgress valor) =>
		destino?.Report(valor with { TabelasConcluidas = Volatile.Read(ref _concluidas), TabelasTotal = tabelasTotal });

	public void TabelaConcluida(string tabela)
	{
		Interlocked.Increment(ref _concluidas);
		Report(new SyncProgress(tabela, 1, 1));
	}
}
