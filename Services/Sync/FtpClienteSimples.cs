using System.Globalization;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace PegadaMVM.Services.Sync;

/// <summary>
/// Cliente FTP minimo (modo passivo, binario) direto em socket, usado pelo MarketingDownloadService (copiado do WJMVM).
///
/// Substitui o FtpWebRequest: no iPad fisico (build de dispositivo, AOT + interpretador) ele ficava
/// pendurado para sempre ja na listagem da pasta ("Verificando arquivos no servidor FTP..."), sem
/// erro, enquanto no simulador/Mac a mesma listagem respondia em meio segundo - e as chamadas
/// assincronas dele ignoram Timeout. Aqui toda espera (conexao, resposta do servidor, cada leitura
/// do canal de dados) tem timeout proprio e vira erro no log em vez de travar a sincronizacao.
///
/// Uma instancia = uma sessao de controle (login uma vez, varios LIST/RETR em sequencia).
/// </summary>
public sealed class FtpClienteSimples : IAsyncDisposable
{
	private static readonly Regex RespostaPasv = new(@"\((\d+),(\d+),(\d+),(\d+),(\d+),(\d+)\)", RegexOptions.Compiled);

	private readonly string _servidor;
	private readonly TimeSpan _timeout;
	private TcpClient? _controle;
	private StreamReader? _leitor;
	private Stream? _fluxo;

	public FtpClienteSimples(string servidor, TimeSpan timeout)
	{
		_servidor = servidor;
		_timeout = timeout;
	}

	public async Task ConectarAsync(string usuario, string senha, CancellationToken cancellationToken)
	{
		_controle = await ConectarTcpAsync(_servidor, 21, cancellationToken).ConfigureAwait(false);
		_fluxo = _controle.GetStream();
		_leitor = new StreamReader(_fluxo, Encoding.UTF8, false, 1024, leaveOpen: true);

		await EsperarRespostaAsync(220, cancellationToken).ConfigureAwait(false);

		var usuarioResposta = await EnviarComandoAsync($"USER {usuario}", cancellationToken).ConfigureAwait(false);
		if (usuarioResposta.Codigo == 331)
			await EnviarEValidarAsync($"PASS {senha}", 230, cancellationToken).ConfigureAwait(false);
		else if (usuarioResposta.Codigo != 230)
			throw new IOException($"login FTP recusado ({usuarioResposta.Texto})");

		await EnviarEValidarAsync("TYPE I", 200, cancellationToken).ConfigureAwait(false);
	}

	/// <summary>Linhas cruas do LIST (formato DOS/IIS ou Unix - quem interpreta e o chamador).</summary>
	public async Task<List<string>> ListarAsync(string caminho, CancellationToken cancellationToken)
	{
		using var dados = await AbrirCanalDadosAsync(cancellationToken).ConfigureAwait(false);
		await EnviarEValidarAsync($"LIST {caminho}", 125, 150, cancellationToken).ConfigureAwait(false);

		var linhas = new List<string>();
		using (var leitorDados = new StreamReader(dados.GetStream(), Encoding.UTF8))
		{
			while (await ComTimeoutAsync(t => leitorDados.ReadLineAsync(t).AsTask(), cancellationToken).ConfigureAwait(false) is { } linha)
				linhas.Add(linha);
		}

		await EsperarRespostaAsync(226, 250, cancellationToken).ConfigureAwait(false);
		return linhas;
	}

	/// <summary>Baixa o arquivo pro stream de destino; progresso = bytes lidos ate agora.</summary>
	public async Task<long> BaixarAsync(string caminho, Stream destino, Action<long>? progresso, CancellationToken cancellationToken)
	{
		using var dados = await AbrirCanalDadosAsync(cancellationToken).ConfigureAwait(false);
		await EnviarEValidarAsync($"RETR {caminho}", 125, 150, cancellationToken).ConfigureAwait(false);

		var origem = dados.GetStream();
		var buffer = new byte[81920];
		long total = 0;
		long ultimoReporte = 0;

		while (true)
		{
			var lidos = await ComTimeoutAsync(t => origem.ReadAsync(buffer, t).AsTask(), cancellationToken).ConfigureAwait(false);
			if (lidos == 0)
				break;

			await destino.WriteAsync(buffer.AsMemory(0, lidos), cancellationToken).ConfigureAwait(false);
			total += lidos;

			if (total - ultimoReporte >= 512 * 1024)
			{
				ultimoReporte = total;
				progresso?.Invoke(total);
			}
		}

		dados.Close();
		await EsperarRespostaAsync(226, 250, cancellationToken).ConfigureAwait(false);
		return total;
	}

	/// <summary>
	/// PASV. Usa o host do controle em vez do IP devolvido (mesmo comportamento padrao do curl) -
	/// protege contra servidor atras de NAT que anuncia IP interno.
	/// </summary>
	private async Task<TcpClient> AbrirCanalDadosAsync(CancellationToken cancellationToken)
	{
		var resposta = await EnviarEValidarAsync("PASV", 227, cancellationToken).ConfigureAwait(false);
		var partes = RespostaPasv.Match(resposta.Texto);
		if (!partes.Success)
			throw new IOException($"resposta PASV inesperada ({resposta.Texto})");

		var porta = int.Parse(partes.Groups[5].Value, CultureInfo.InvariantCulture) * 256
			+ int.Parse(partes.Groups[6].Value, CultureInfo.InvariantCulture);

		return await ConectarTcpAsync(_servidor, porta, cancellationToken).ConfigureAwait(false);
	}

	private async Task<TcpClient> ConectarTcpAsync(string host, int porta, CancellationToken cancellationToken)
	{
		var cliente = new TcpClient();
		try
		{
			await ComTimeoutAsync(async t => { await cliente.ConnectAsync(host, porta, t).ConfigureAwait(false); return true; }, cancellationToken)
				.ConfigureAwait(false);
			return cliente;
		}
		catch
		{
			cliente.Dispose();
			throw;
		}
	}

	private async Task<(int Codigo, string Texto)> EnviarEValidarAsync(string comando, int esperado, CancellationToken cancellationToken) =>
		await EnviarEValidarAsync(comando, esperado, esperado, cancellationToken).ConfigureAwait(false);

	private async Task<(int Codigo, string Texto)> EnviarEValidarAsync(string comando, int esperado1, int esperado2, CancellationToken cancellationToken)
	{
		var resposta = await EnviarComandoAsync(comando, cancellationToken).ConfigureAwait(false);
		if (resposta.Codigo != esperado1 && resposta.Codigo != esperado2)
			throw new IOException($"{NomeComando(comando)}: {resposta.Texto}");
		return resposta;
	}

	private async Task<(int Codigo, string Texto)> EnviarComandoAsync(string comando, CancellationToken cancellationToken)
	{
		var bytes = Encoding.UTF8.GetBytes(comando + "\r\n");
		await ComTimeoutAsync(async t => { await _fluxo!.WriteAsync(bytes, t).ConfigureAwait(false); return true; }, cancellationToken)
			.ConfigureAwait(false);
		return await LerRespostaAsync(cancellationToken).ConfigureAwait(false);
	}

	private async Task EsperarRespostaAsync(int esperado, CancellationToken cancellationToken) =>
		await EsperarRespostaAsync(esperado, esperado, cancellationToken).ConfigureAwait(false);

	private async Task EsperarRespostaAsync(int esperado1, int esperado2, CancellationToken cancellationToken)
	{
		var resposta = await LerRespostaAsync(cancellationToken).ConfigureAwait(false);
		if (resposta.Codigo != esperado1 && resposta.Codigo != esperado2)
			throw new IOException(resposta.Texto);
	}

	/// <summary>Resposta de varias linhas: "150-..." ate a linha "150 ..." (RFC 959).</summary>
	private async Task<(int Codigo, string Texto)> LerRespostaAsync(CancellationToken cancellationToken)
	{
		var primeira = await LerLinhaControleAsync(cancellationToken).ConfigureAwait(false);
		if (primeira.Length < 3 || !int.TryParse(primeira.AsSpan(0, 3), NumberStyles.None, CultureInfo.InvariantCulture, out var codigo))
			throw new IOException($"resposta FTP inválida ({primeira})");

		var texto = primeira;
		if (primeira.Length > 3 && primeira[3] == '-')
		{
			var fim = primeira[..3] + " ";
			string linha;
			do
			{
				linha = await LerLinhaControleAsync(cancellationToken).ConfigureAwait(false);
			} while (!linha.StartsWith(fim, StringComparison.Ordinal));
			texto = linha;
		}

		return (codigo, texto);
	}

	private async Task<string> LerLinhaControleAsync(CancellationToken cancellationToken) =>
		await ComTimeoutAsync(t => _leitor!.ReadLineAsync(t).AsTask(), cancellationToken).ConfigureAwait(false)
			?? throw new IOException("o servidor FTP fechou a conexão");

	private async Task<T> ComTimeoutAsync<T>(Func<CancellationToken, Task<T>> operacao, CancellationToken cancellationToken)
	{
		using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		limite.CancelAfter(_timeout);
		try
		{
			return await operacao(limite.Token).ConfigureAwait(false);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
			throw new TimeoutException($"sem resposta do servidor FTP há {_timeout.TotalSeconds:0}s");
		}
	}

	private static string NomeComando(string comando) =>
		comando.StartsWith("PASS ", StringComparison.Ordinal) ? "PASS" : comando;

	public async ValueTask DisposeAsync()
	{
		if (_controle is { Connected: true } && _fluxo is not null)
		{
			try
			{
				var quit = Encoding.ASCII.GetBytes("QUIT\r\n");
				await _fluxo.WriteAsync(quit).AsTask().WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
			}
			catch
			{
				// Encerrando de qualquer jeito.
			}
		}

		_leitor?.Dispose();
		_controle?.Dispose();
	}
}
