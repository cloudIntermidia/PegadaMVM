namespace PegadaMVM.Idiomas;

/// <summary>Uso no XAML: Text="{idiomas:Traduzir LoginBtnEntrar}".</summary>
[ContentProperty(nameof(Chave))]
[AcceptEmptyServiceProvider]
public class TraduzirExtension : IMarkupExtension<BindingBase>
{
	public string Chave { get; set; } = string.Empty;

	public BindingBase ProvideValue(IServiceProvider serviceProvider) =>
		new Binding($"[{Chave}]", BindingMode.OneWay, source: Traducao.Instancia);

	object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
