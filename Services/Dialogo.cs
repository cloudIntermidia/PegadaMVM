namespace PegadaMVM.Services;

/// <summary>Avisos por cima da tela que estiver na frente, inclusive as abertas como modal.</summary>
public static class Dialogo
{
	private const string NomeApp = "Pegada";

	private static Page? Raiz => Application.Current?.Windows.FirstOrDefault()?.Page;

	private static Page? Atual => Raiz?.Navigation.ModalStack.LastOrDefault() ?? Raiz;

	public static Task AvisarAsync(string mensagem, string titulo = NomeApp) =>
		Atual?.DisplayAlert(titulo, mensagem, "OK") ?? Task.CompletedTask;

	public static Task<bool> PerguntarAsync(string mensagem, string titulo, string sim, string nao) =>
		Atual?.DisplayAlert(titulo, mensagem, sim, nao) ?? Task.FromResult(false);

	/// <summary>Null se cancelar.</summary>
	public static Task<string?> PedirTextoAsync(string mensagem, Keyboard teclado) =>
		Atual?.DisplayPromptAsync(NomeApp, mensagem, "OK", Idiomas.Traducao.Instancia["CatalogoImpressaoCancelar"], keyboard: teclado)! ?? Task.FromResult<string?>(null);

	/// <summary>Erro de banco ou de rede vira aviso em vez de fechar o app.</summary>
	public static async Task ProtegerAsync(Func<Task> acao)
	{
		try
		{
			await acao();
		}
		catch (Exception ex)
		{
			await AvisarAsync(ex.Message);
		}
	}

	public static Task AbrirModalAsync(Page pagina) => Raiz?.Navigation.PushModalAsync(pagina) ?? Task.CompletedTask;

	public static Task FecharModalAsync() => Raiz?.Navigation.PopModalAsync() ?? Task.CompletedTask;
}
