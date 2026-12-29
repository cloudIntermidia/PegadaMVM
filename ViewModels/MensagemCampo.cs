using PegadaMVM.Idiomas;

namespace PegadaMVM.ViewModels;

/// <summary>Mensagens de validacao dos cadastros, montadas como no PegadaIOS (-validateInputs). Null = campo certo.</summary>
public static class MensagemCampo
{
	public static string? Obrigatorio(string? valor, string campo) => string.IsNullOrEmpty(valor)
		? $"{Traducao.Instancia["GlobalMsgInformarCampo"]} '{campo}'"
		: null;

	public static string? Tamanho(string? valor, int maximo, string campo) => valor?.Length > maximo
		? $"{Traducao.Instancia["GlobalMsgCampo"]} '{campo}' {Traducao.Instancia["GlobalMsgExcedeuCaracteres"]}"
		: null;
}
