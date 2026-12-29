using System.Globalization;
using System.Text.RegularExpressions;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Baixa os arquivos da aba Comunicacao da pasta de marketing do FTP - porte de
/// MarketingFtpDownloadService (PegadaMV): so o que ainda nao existe aqui ou mudou de tamanho, e um
/// arquivo com erro nao impede os demais. Servidor e credenciais ficam nos parametros FTPMARKETING*
/// (Resources/Raw/DDL/segredos.sql).
/// </summary>
public class MarketingDownloadService
{
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

	// "-rw-r--r-- 1 owner group 425180 Feb 08 2017 100.jpg" e "02-08-17  04:11PM  425180 100.jpg" (IIS).
	private static readonly Regex LinhaUnix = new(@"^-\S*\s+\d+\s+\S+\s+\S+\s+(\d+)\s+\w{3}\s+\d{1,2}\s+[\d:]{4,5}\s+(.+)$", RegexOptions.Compiled);
	private static readonly Regex LinhaDos = new(@"^\d{2}-\d{2}-\d{2,4}\s+\d{1,2}:\d{2}(?:AM|PM)?\s+(\d+)\s+(.+)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

	private readonly ParametroSincronizacaoStore _parametros;

	public MarketingDownloadService(ParametroSincronizacaoStore parametros)
	{
		_parametros = parametros;
	}

	/// <summary>Onde a aba Comunicacao encontra os arquivos (MarketingLocalStorage do PegadaMV).</summary>
	public static string PastaLocal => Path.Combine(FileSystem.AppDataDirectory, "Marketing");

	/// <summary>Devolve os erros encontrados; vazio = tudo atualizado.</summary>
	public async Task<List<string>> BaixarAsync(IProgress<SyncProgress>? progresso, CancellationToken cancellationToken)
	{
		var erros = new List<string>();
		progresso?.Report(new SyncProgress(string.Empty, 0, 0, Marketing: true));

		var servidor = await _parametros.ObterValorAsync("FTPMARKETINGSERVIDOR").ConfigureAwait(false);
		var usuario = await _parametros.ObterValorAsync("FTPMARKETINGUSUARIO").ConfigureAwait(false);
		var senha = await _parametros.ObterValorAsync("FTPMARKETINGSENHA").ConfigureAwait(false);
		var pastaRemota = "/" + (await _parametros.ObterValorAsync("FTPMARKETINGPASTA").ConfigureAwait(false))?.Trim('/');

		if (string.IsNullOrWhiteSpace(servidor) || string.IsNullOrWhiteSpace(usuario) || senha is null)
		{
			erros.Add("Parâmetros FTPMARKETING* não configurados.");
			return erros;
		}

		Directory.CreateDirectory(PastaLocal);

		FtpClienteSimples? ftp = null;
		async Task<FtpClienteSimples> ConectarAsync()
		{
			var cliente = new FtpClienteSimples(servidor, Timeout);
			try
			{
				await cliente.ConectarAsync(usuario, senha, cancellationToken).ConfigureAwait(false);
				return cliente;
			}
			catch
			{
				await cliente.DisposeAsync().ConfigureAwait(false);
				throw;
			}
		}

		try
		{
			ftp = await ConectarAsync().ConfigureAwait(false);
			var arquivos = (await ftp.ListarAsync(pastaRemota, cancellationToken).ConfigureAwait(false))
				.Select(InterpretarLinha)
				.OfType<(string Nome, long Tamanho)>()
				.Where(a => new FileInfo(Path.Combine(PastaLocal, a.Nome)) is not { Exists: true } local || local.Length != a.Tamanho)
				.ToList();

			for (var i = 0; i < arquivos.Count; i++)
			{
				cancellationToken.ThrowIfCancellationRequested();
				progresso?.Report(new SyncProgress(arquivos[i].Nome, i, arquivos.Count, i, arquivos.Count, Marketing: true));

				try
				{
					ftp ??= await ConectarAsync().ConfigureAwait(false);
					await BaixarArquivoAsync(ftp, $"{pastaRemota}/{arquivos[i].Nome}", Path.Combine(PastaLocal, arquivos[i].Nome), cancellationToken).ConfigureAwait(false);
				}
				catch (Exception ex) when (ex is not OperationCanceledException)
				{
					erros.Add($"{arquivos[i].Nome}: {ex.Message}");

					// A sessao pode ter ficado no meio de uma transferencia: o proximo arquivo abre outra.
					if (ftp is not null)
						await ftp.DisposeAsync().ConfigureAwait(false);
					ftp = null;

					if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
						break;
				}
			}

			var total = Math.Max(arquivos.Count, 1);
			progresso?.Report(new SyncProgress(string.Empty, total, total, total, total, Marketing: true));
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			erros.Add(ex.Message);
		}
		finally
		{
			if (ftp is not null)
				await ftp.DisposeAsync().ConfigureAwait(false);
		}

		return erros;
	}

	/// <summary>Null para pastas e linhas que nao sao de arquivo.</summary>
	private static (string Nome, long Tamanho)? InterpretarLinha(string linha)
	{
		var partes = LinhaUnix.Match(linha.TrimEnd());
		if (!partes.Success)
			partes = LinhaDos.Match(linha.TrimEnd());

		// O nome vem do servidor e vira caminho local: nada que saia da pasta de marketing.
		if (!partes.Success || partes.Groups[2].Value is not { } nome || nome is "." or ".." || nome.Contains('/') || nome.Contains('\\'))
			return null;

		return (nome, long.Parse(partes.Groups[1].Value, CultureInfo.InvariantCulture));
	}

	/// <summary>Baixa num temporario e so troca no fim: download interrompido nao deixa arquivo truncado.</summary>
	private static async Task BaixarArquivoAsync(FtpClienteSimples ftp, string caminhoRemoto, string destino, CancellationToken cancellationToken)
	{
		var temporario = destino + ".download";
		try
		{
			await using (var arquivo = File.Create(temporario))
				await ftp.BaixarAsync(caminhoRemoto, arquivo, null, cancellationToken).ConfigureAwait(false);

			File.Move(temporario, destino, overwrite: true);
		}
		finally
		{
			File.Delete(temporario);
		}
	}
}
