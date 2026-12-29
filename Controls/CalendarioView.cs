using System.Globalization;
using System.Windows.Input;
using PegadaMVM.Idiomas;

namespace PegadaMVM.Controls;

/// <summary>Calendario de um mes. Tocar num dia executa EscolherCommand com a data; as setas trocam de mes.</summary>
public class CalendarioView : ContentView
{
	private const int DiasSemana = 7;
	private const int Semanas = 6;

	private static readonly Color CorDestaque = Color.FromArgb("#3B86F7");

	public static readonly BindableProperty DataProperty =
		BindableProperty.Create(nameof(Data), typeof(DateTime?), typeof(CalendarioView));

	public static readonly BindableProperty MinimaProperty =
		BindableProperty.Create(nameof(Minima), typeof(DateTime?), typeof(CalendarioView));

	public static readonly BindableProperty MaximaProperty =
		BindableProperty.Create(nameof(Maxima), typeof(DateTime?), typeof(CalendarioView));

	public static readonly BindableProperty EscolherCommandProperty =
		BindableProperty.Create(nameof(EscolherCommand), typeof(ICommand), typeof(CalendarioView));

	private readonly Label _titulo = new() { FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Colors.Black, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
	private readonly Label[] _semana = new Label[DiasSemana];
	private readonly Button[] _dias = new Button[DiasSemana * Semanas];
	private DateTime _mes = DateTime.Today;

	public CalendarioView()
	{
		var grade = new Grid { RowDefinitions = [new(40), new(24)], WidthRequest = 308 };
		for (var i = 0; i < DiasSemana; i++)
			grade.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
		for (var i = 0; i < Semanas; i++)
			grade.RowDefinitions.Add(new RowDefinition(40));

		grade.Add(CriarBotao("‹", 26, (_, _) => TrocarMes(-1)));
		grade.Add(_titulo, 1);
		Grid.SetColumnSpan(_titulo, DiasSemana - 2);
		grade.Add(CriarBotao("›", 26, (_, _) => TrocarMes(1)), DiasSemana - 1);

		for (var i = 0; i < DiasSemana; i++)
		{
			_semana[i] = new Label { FontSize = 12, TextColor = Color.FromArgb("#8A8F99"), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
			grade.Add(_semana[i], i, 1);
		}

		for (var i = 0; i < _dias.Length; i++)
		{
			_dias[i] = CriarBotao(string.Empty, 17, AoTocarDia);
			grade.Add(_dias[i], i % DiasSemana, i / DiasSemana + 2);
		}

		Content = grade;
	}

	/// <summary>Data marcada; nula abre no mes atual.</summary>
	public DateTime? Data
	{
		get => (DateTime?)GetValue(DataProperty);
		set => SetValue(DataProperty, value);
	}

	/// <summary>Os dias fora de Minima e Maxima aparecem apagados e nao podem ser escolhidos.</summary>
	public DateTime? Minima
	{
		get => (DateTime?)GetValue(MinimaProperty);
		set => SetValue(MinimaProperty, value);
	}

	public DateTime? Maxima
	{
		get => (DateTime?)GetValue(MaximaProperty);
		set => SetValue(MaximaProperty, value);
	}

	public ICommand? EscolherCommand
	{
		get => (ICommand?)GetValue(EscolherCommandProperty);
		set => SetValue(EscolherCommandProperty, value);
	}

	/// <summary>Volta ao mes da data marcada; chamar ao abrir.</summary>
	public void Abrir()
	{
		_mes = Data ?? Minima ?? DateTime.Today;
		Preencher();
	}

	private static Button CriarBotao(string texto, double fonte, EventHandler toque)
	{
		var botao = new Button
		{
			Text = texto,
			FontSize = fonte,
			TextColor = CorDestaque,
			BackgroundColor = Colors.Transparent,
			BorderWidth = 0,
			CornerRadius = 20,
			Padding = 0,
			MinimumHeightRequest = 0,
			MinimumWidthRequest = 0,
			WidthRequest = 40,
			HeightRequest = 40,
			HorizontalOptions = LayoutOptions.Center,
		};
		botao.Clicked += toque;
		return botao;
	}

	private void TrocarMes(int passo)
	{
		_mes = _mes.AddMonths(passo);
		Preencher();
	}

	private void Preencher()
	{
		var cultura = CultureInfo.GetCultureInfo(Traducao.Instancia.Idioma);
		var titulo = _mes.ToString("MMMM yyyy", cultura);
		_titulo.Text = char.ToUpper(titulo[0], cultura) + titulo[1..];

		for (var i = 0; i < DiasSemana; i++)
			_semana[i].Text = cultura.DateTimeFormat.AbbreviatedDayNames[i].TrimEnd('.');

		var primeiro = new DateTime(_mes.Year, _mes.Month, 1);
		var inicio = (int)primeiro.DayOfWeek;
		var total = DateTime.DaysInMonth(_mes.Year, _mes.Month);
		for (var i = 0; i < _dias.Length; i++)
		{
			var dia = i - inicio;
			var botao = _dias[i];
			botao.IsVisible = dia >= 0 && dia < total;
			if (!botao.IsVisible)
				continue;

			var data = primeiro.AddDays(dia);
			var marcada = data == Data?.Date;
			var permitida = !(data < Minima?.Date) && !(data > Maxima?.Date);
			botao.BindingContext = data;
			botao.InputTransparent = !permitida;
			botao.Opacity = permitida ? 1 : 0.25;
			botao.Text = data.Day.ToString();
			botao.BackgroundColor = marcada ? CorDestaque : Colors.Transparent;
			botao.TextColor = marcada ? Colors.White : data == DateTime.Today ? CorDestaque : Colors.Black;
		}
	}

	private void AoTocarDia(object? sender, EventArgs e)
	{
		if (sender is Button { BindingContext: DateTime data })
			EscolherCommand?.Execute(data);
	}
}
