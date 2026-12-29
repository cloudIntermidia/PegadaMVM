using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.ViewModels;

/// <summary>Aba Comunicacao (ComunicacaoPageViewModel do PegadaMV): materiais de marketing, redes sociais e site.</summary>
public partial class ComunicacaoViewModel : BaseViewModel
{
	private static readonly string?[] UrlPorSegmento = [null, "URLFACEBOOK", "URLINSTAGRAM", "URLYOUTUBE", "URLSITE"];

	private readonly MarketingService _marketingService;
	private readonly SessaoService _sessaoService;
	private int _segmento;

	[ObservableProperty] private IReadOnlyList<GrupoMarketing> grupos = [];
	[ObservableProperty] private Marketing? selecionado;
	[ObservableProperty] private string mensagemEspera = string.Empty;

	/// <summary>Endereco da rede social em exibicao; null se nao estiver cadastrado.</summary>
	[ObservableProperty] private string? url;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsSite))]
	private bool isMarketing = true;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsImagem))]
	[NotifyPropertyChangedFor(nameof(IsDocumento))]
	private string? arquivo;

	public ComunicacaoViewModel(MarketingService marketingService, SessaoService sessaoService)
	{
		_marketingService = marketingService;
		_sessaoService = sessaoService;
	}

	public bool IsSite => !IsMarketing;
	public bool IsImagem => Arquivo is not null && Selecionado?.TipoArquivo == "IMG";

	/// <summary>PDF ou video, exibidos pelo WebView.</summary>
	public bool IsDocumento => Arquivo is not null && !IsImagem;

	private static string T(string chave) => Traducao.Instancia[chave];

	[RelayCommand]
	private Task CarregarAsync() => Dialogo.ProtegerAsync(async () => Grupos = await _marketingService.BuscarAsync());

	public Task SelecionarSegmentoAsync(int segmento) => Dialogo.ProtegerAsync(async () =>
	{
		_segmento = segmento;
		Url = null;
		IsMarketing = segmento == 0;
		if (UrlPorSegmento[segmento] is not { } parametro)
			return;

		var endereco = await _marketingService.BuscarUrlAsync(parametro, _sessaoService.UsuarioLogado?.CodMarca);
		if (segmento == _segmento)
			Url = endereco;
	});

	partial void OnSelecionadoChanged(Marketing? value)
	{
		Arquivo = value is null ? null : MarketingService.BuscarArquivo(value.NomeArquivo);
		if (value is not null && Arquivo is null)
			_ = Dialogo.AvisarAsync(T("ComunicacaoMsgArquivoNaoSincronizado"));
	}

	[RelayCommand]
	private Task EnviarMarketingAsync() => Dialogo.ProtegerAsync(async () =>
	{
		if (Selecionado is not { } material)
		{
			await Dialogo.AvisarAsync(T("ComunicacaoMsgSelecionarMarketing"));
			return;
		}

		var emails = await Dialogo.PedirTextoAsync(T("ComunicacaoMsgDigiteEmail"), Keyboard.Email);
		if (string.IsNullOrWhiteSpace(emails))
			return;

		await Dialogo.AvisarAsync(T(await EnviarAsync(material, emails.Trim())));
	});

	/// <summary>Chave da mensagem com o resultado.</summary>
	private async Task<string> EnviarAsync(Marketing material, string emails)
	{
		MensagemEspera = $"{T("PedidoPageVMMessgeEnviandoEmail")} {emails}";
		IsBusy = true;
		try
		{
			var retorno = await _marketingService.EnviarPorEmailAsync(material, emails);
			if (retorno.Sucesso)
				return "ComunicacaoMsgEmailEnviado";

			return retorno.Excecao?.Contains("SIZE LIMITS", StringComparison.OrdinalIgnoreCase) == true
				? "ComunicacaoMsgAnexoExcedeLimite"
				: "ComunicacaoMsgErroEnviarEmail";
		}
		catch (Exception ex)
		{
			LogTransmissao.RegistrarErro($"EnviarMarketing: {material.NomeArquivo}", ex);
			return "ComunicacaoMsgErroEnviarEmail";
		}
		finally
		{
			IsBusy = false;
		}
	}
}
