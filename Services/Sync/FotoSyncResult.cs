namespace PegadaMVM.Services.Sync;

/// <summary>
/// Resultado da sincronizacao de fotos de uma tabela (TBT_FOTO_PRODUTO, TBT_FOTO_PRODUTO_EXTRA...).
/// ErroGeral e preenchido quando a tabela inteira falhou antes de baixar qualquer lote (ex:
/// GetBlocosIDsFotos deu erro - servidor fora do ar, ou a propria tabela nao existe do lado
/// dele) - diferente de Falhas, que conta lotes individuais que falharam dentro de uma
/// sincronizacao que, no geral, conseguiu progredir.
/// </summary>
public record FotoSyncResult(string NomeTabelaCliente, int TotalFaltando, int Baixadas, int Falhas, string? ErroGeral = null)
{
	public static FotoSyncResult Falhou(string nomeTabelaCliente, string mensagem) =>
		new(nomeTabelaCliente, 0, 0, 0, mensagem);
}
