using PegadaMVM.Services.Sync.Contracts;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Baixa as tabelas de foto, uma por vez (os lotes de cada uma vao em paralelo - ver FotoSyncEngine).
/// Uma tabela que falha por inteiro vira mensagem de erro e nao impede as outras.
/// </summary>
public class FotoSyncService
{
	private readonly FotoSyncEngine _fotoSyncEngine;

	public FotoSyncService(FotoSyncEngine fotoSyncEngine)
	{
		_fotoSyncEngine = fotoSyncEngine;
	}

	/// <summary>Devolve os erros encontrados; vazio = todas as fotos atualizadas.</summary>
	public async Task<List<string>> SincronizarFotosAsync(IReadOnlyList<SyncTableConfig> tabelas, SyncProgressoGeral progresso, CancellationToken cancellationToken)
	{
		var erros = new List<string>();

		foreach (var tabela in tabelas)
		{
			cancellationToken.ThrowIfCancellationRequested();

			try
			{
				var resultado = await _fotoSyncEngine.SincronizarAsync(tabela, progresso, cancellationToken).ConfigureAwait(false);
				if (resultado.Falhas > 0)
					erros.Add($"{tabela.NomeTabelaCliente}: {resultado.Falhas} foto(s) não baixada(s).");
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				erros.Add($"{tabela.NomeTabelaCliente}: {ex.InnerException?.Message ?? ex.Message}");
			}

			progresso.TabelaConcluida(tabela.NomeTabelaCliente);
		}

		return erros;
	}
}
