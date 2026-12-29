using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace PegadaMVM.Idiomas;

/// <summary>
/// Textos fixos do app em pt/en/es (Resources/Idiomas/AppResources*.resx), com as mesmas chaves e
/// textos do PegadaMV. Trocar o Idioma atualiza na hora tudo que usa {idiomas:Traduzir Chave}.
///
/// Nao definir NeutralLanguage no csproj: a cultura escolhida la deixa de consultar o resx dela.
/// </summary>
public sealed class Traducao : INotifyPropertyChanged
{
	public const string IdiomaPadrao = "pt";
	private const string ChavePreferencia = "Culture";

	private static readonly ResourceManager Recursos = new("PegadaMVM.Resources.Idiomas.AppResources", typeof(Traducao).Assembly);

	public static Traducao Instancia { get; } = new();

	private CultureInfo _cultura;

	private Traducao()
	{
		_cultura = CultureInfo.GetCultureInfo(Preferences.Default.Get(ChavePreferencia, IdiomaPadrao));
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	public string this[string chave] => Recursos.GetString(chave, _cultura) ?? chave;

	/// <summary>Session.Idioma do PegadaMV: "pt", "en" ou "es". So vale nesta execucao ate Salvar().</summary>
	public string Idioma
	{
		get => _cultura.TwoLetterISOLanguageName;
		set
		{
			if (value == Idioma)
				return;

			_cultura = CultureInfo.GetCultureInfo(value);
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
		}
	}

	/// <summary>Utils.Settings.Culture do PegadaMV: gravado ao entrar, e o idioma que a tela de Login ja abre marcado.</summary>
	public void Salvar() => Preferences.Default.Set(ChavePreferencia, Idioma);
}
