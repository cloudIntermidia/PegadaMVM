namespace PegadaMVM.Services;

/// <summary>
/// Log de transmissao exibido em "Visualizar Log" no Login - porte de TransmissaoLogger (PegadaMV).
/// A transmissao de pedidos deve registrar aqui quando for implementada neste app.
/// </summary>
public static class LogTransmissao
{
	private const long TamanhoMaximoBytes = 1024 * 1024;
	private static readonly object Trava = new();

	private static string Caminho => Path.Combine(FileSystem.AppDataDirectory, "transmissao_pedido.log");

	public static void Registrar(string mensagem)
	{
		lock (Trava)
		{
			try
			{
				// Passou do limite: mantem so a metade final.
				if (File.Exists(Caminho) && new FileInfo(Caminho).Length > TamanhoMaximoBytes)
				{
					var conteudo = File.ReadAllText(Caminho);
					File.WriteAllText(Caminho, conteudo[(conteudo.Length / 2)..]);
				}

				File.AppendAllText(Caminho, $"{DateTime.Now:dd/MM/yyyy HH:mm:ss.fff} - {mensagem}{Environment.NewLine}");
			}
			catch (Exception ex)
			{
				// Falha no log nao pode interromper a transmissao.
				System.Diagnostics.Debug.WriteLine($"[LogTransmissao] {ex.Message}");
			}
		}
	}

	public static void RegistrarErro(string mensagem, Exception ex) => Registrar($"ERRO - {mensagem}: {ex}");

	public static string Ler()
	{
		lock (Trava)
			return File.Exists(Caminho) ? File.ReadAllText(Caminho) : string.Empty;
	}

	public static void Limpar()
	{
		lock (Trava)
			File.Delete(Caminho);
	}
}
