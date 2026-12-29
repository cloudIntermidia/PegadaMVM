namespace PegadaMVM.Services.Sync;

/// <summary>
/// Erro explicito de sincronizacao. No app Xamarin de referencia, o HttpManager engolia
/// excecoes de rede e retornava null silenciosamente - essa foi a causa raiz identificada
/// do "furo" de blocos (uma tabela parava de baixar no meio e nada acusava erro). Aqui a
/// regra e o oposto: qualquer falha, de rede ou de validacao, sempre vira uma SyncException.
/// Nunca um retorno nulo silencioso.
/// </summary>
public class SyncException : Exception
{
	public SyncException(string message) : base(message)
	{
	}

	public SyncException(string message, Exception innerException) : base(message, innerException)
	{
	}

	/// <summary>
	/// True quando o servidor nem respondeu (sem conexao, timeout): vale para todas as tabelas, entao
	/// a sincronizacao para. False = ele respondeu recusando ou com dado invalido, problema so daquela.
	/// </summary>
	public bool FalhaDeRede => InnerException is HttpRequestException or TaskCanceledException or IOException
		|| InnerException is SyncException { FalhaDeRede: true };
}
