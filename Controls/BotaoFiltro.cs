using PegadaMVM.Behaviors;
using System.Windows.Input;

namespace PegadaMVM.Controls;

/// <summary>Botao claro das barras e paineis de filtro: o texto quebra em ate Linhas e encolhe se a palavra nao couber.</summary>
public class BotaoFiltro : Border
{
	private static readonly Color CorTexto = Color.FromArgb("#555555");
	private static readonly Color CorPressionado = Color.FromArgb("#E5E5E5");

	public static readonly BindableProperty TextoProperty =
		BindableProperty.Create(nameof(Texto), typeof(string), typeof(BotaoFiltro), string.Empty,
			propertyChanged: (view, _, novo) => ((BotaoFiltro)view)._rotulo.Text = (string?)novo);

	public static readonly BindableProperty ComandoProperty =
		BindableProperty.Create(nameof(Comando), typeof(ICommand), typeof(BotaoFiltro));

	private readonly RotuloAjustavel _rotulo = new()
	{
		TextColor = CorTexto,
		FontAttributes = FontAttributes.Bold,
		MaxLines = 2,
		LineBreakMode = LineBreakMode.WordWrap,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
		InputTransparent = true,
	};

	public BotaoFiltro()
	{
		BackgroundColor = Colors.White;
		StrokeThickness = 0;
		StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 0 };
		Padding = new Thickness(EscalaTela.Fator * 14, 0);
		Content = _rotulo;

		var toque = new TapGestureRecognizer();
		toque.Tapped += async (_, _) =>
		{
			if (!IsEnabled || Comando?.CanExecute(Parametro) != true)
				return;

			BackgroundColor = CorPressionado;
			Comando.Execute(Parametro);
			await Task.Delay(120);
			BackgroundColor = Colors.White;
		};
		GestureRecognizers.Add(toque);
	}

	public string Texto
	{
		get => (string)GetValue(TextoProperty);
		set => SetValue(TextoProperty, value);
	}

	public ICommand? Comando
	{
		get => (ICommand?)GetValue(ComandoProperty);
		set => SetValue(ComandoProperty, value);
	}

	public object? Parametro { get; set; }

	public double Fonte
	{
		set => _rotulo.FontSize = value;
	}

	public bool Negrito
	{
		set => _rotulo.FontAttributes = value ? FontAttributes.Bold : FontAttributes.None;
	}

	protected override void OnPropertyChanged(string? propertyName = null)
	{
		base.OnPropertyChanged(propertyName);
		if (propertyName == nameof(IsEnabled))
			Opacity = IsEnabled ? 1 : 0.5;
	}
}
