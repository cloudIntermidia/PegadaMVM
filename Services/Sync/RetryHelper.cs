namespace PegadaMVM.Services.Sync;

/// <summary>
/// Retentativa com backoff exponencial simples. Deliberadamente pequeno e sem dependencia
/// externa (ex: Polly) para manter o projeto-modelo enxuto - trocar por uma biblioteca
/// dedicada e uma evolucao natural se o cenario de rede em campo exigir algo mais
/// sofisticado (jitter, circuit breaker, etc.).
/// </summary>
public static class RetryHelper
{
	public static async Task<T> ExecutarComRetryAsync<T>(
		Func<Task<T>> acao,
		int maxTentativas,
		TimeSpan esperaInicial,
		string descricaoOperacao)
	{
		Exception? ultimoErro = null;

		for (var tentativa = 1; tentativa <= maxTentativas; tentativa++)
		{
			try
			{
				return await acao();
			}
			catch (Exception ex)
			{
				ultimoErro = ex;

				if (tentativa == maxTentativas)
					break;

				var espera = TimeSpan.FromMilliseconds(esperaInicial.TotalMilliseconds * Math.Pow(2, tentativa - 1));
				await Task.Delay(espera);
			}
		}

		throw new SyncException(
			$"Falha ao executar '{descricaoOperacao}' apos {maxTentativas} tentativa(s).",
			ultimoErro!);
	}
}
