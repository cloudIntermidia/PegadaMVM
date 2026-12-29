using System.Windows.Input;

namespace PegadaMVM.Controls;

/// <summary>
/// Botao de selecao dos cadastros (BotaoComVisualDropView do PegadaMV): o rotulo cinza sobe e diminui quando ha
/// um valor escolhido embaixo dele.
/// </summary>
public class ComboFormulario : Border, IEscalavel
{
	public static readonly BindableProperty RotuloProperty =
		BindableProperty.Create(nameof(Rotulo), typeof(string), typeof(ComboFormulario), propertyChanged: AoMudar);

	public static readonly BindableProperty DescricaoProperty =
		BindableProperty.Create(nameof(Descricao), typeof(string), typeof(ComboFormulario), propertyChanged: AoMudar);

	public static readonly BindableProperty CommandProperty =
		BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(ComboFormulario));

	private readonly Label _rotulo = CriarLabel(Colors.Silver);
	private readonly Label _descricao = CriarLabel(Colors.Black);
	private readonly Image _seta = new() { Source = "icon_dropdown.png", HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start };
	private double _fator = 1;

	public ComboFormulario()
	{
		BackgroundColor = Colors.White;
		Stroke = Color.FromArgb("#E0E0E0");
		StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 5 };
		Padding = 0;

		Content = new Grid
		{
			InputTransparent = true,
			Children = { new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { _rotulo, _descricao } }, _seta },
		};

		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) =>
		{
			// Um comando assincrono em andamento recusa o segundo toque.
			if (Command?.CanExecute(null) == true)
				Command.Execute(null);
		};
		GestureRecognizers.Add(toque);
		Atualizar();
	}

	public string? Rotulo
	{
		get => (string?)GetValue(RotuloProperty);
		set => SetValue(RotuloProperty, value);
	}

	public string? Descricao
	{
		get => (string?)GetValue(DescricaoProperty);
		set => SetValue(DescricaoProperty, value);
	}

	public ICommand? Command
	{
		get => (ICommand?)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public void Escalar(double fator)
	{
		_fator = fator;
		Atualizar();
	}

	private static Label CriarLabel(Color cor) => new()
	{
		TextColor = cor,
		HorizontalTextAlignment = TextAlignment.Center,
		LineBreakMode = LineBreakMode.TailTruncation,
	};

	private static void AoMudar(BindableObject view, object antigo, object novo) => ((ComboFormulario)view).Atualizar();

	private void Atualizar()
	{
		var temValor = !string.IsNullOrEmpty(Descricao);
		_rotulo.Text = Rotulo;
		_rotulo.FontSize = (temValor ? 12 : 17) * _fator;
		_descricao.Text = Descricao;
		_descricao.IsVisible = temValor;
		_descricao.FontSize = 14 * _fator;
		_descricao.Margin = new Thickness(8 * _fator, 0, 37 * _fator, 0);
		_seta.WidthRequest = 35 * _fator;
		_seta.HeightRequest = 34 * _fator;
	}
}
