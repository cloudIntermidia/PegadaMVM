namespace PegadaMVM.Controls;

/// <summary>Abas em linha (SegmentedControl do PegadaMV).</summary>
public class ControleSegmentado : Border, IEscalavel
{
	private readonly Grid _linha = new();
	private readonly List<Border> _abas = [];
	private double _fator = 1;

	/// <summary>Posicao da aba tocada, a partir de zero. Nao dispara ao tocar na que ja esta escolhida.</summary>
	public event Action<int>? AbaSelecionada;

	public ControleSegmentado()
	{
		BackgroundColor = Color.FromArgb("#EAEAEA");
		Stroke = Color.FromArgb("#DCDCDC");
		StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 };
		Padding = 2;
		Content = _linha;
	}

	public int Selecionado { get; private set; }

	public void DefinirAbas(params string[] textos)
	{
		_linha.Clear();
		_linha.ColumnDefinitions.Clear();
		_abas.Clear();

		foreach (var texto in textos)
		{
			var indice = _abas.Count;
			var aba = new Border
			{
				Stroke = Colors.Transparent,
				StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 7 },
				Content = new RotuloAjustavel
				{
					Text = texto,
					MaxLines = 1,
					HorizontalTextAlignment = TextAlignment.Center,
					VerticalTextAlignment = TextAlignment.Center,
					InputTransparent = true,
				},
			};

			var toque = new TapGestureRecognizer();
			toque.Tapped += (_, _) => Selecionar(indice);
			aba.GestureRecognizers.Add(toque);

			_abas.Add(aba);
			_linha.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
			_linha.Add(aba, indice);
		}

		Atualizar();
	}

	public void Escalar(double fator)
	{
		_fator = fator;
		Atualizar();
	}

	private void Selecionar(int indice)
	{
		if (indice == Selecionado)
			return;

		Selecionado = indice;
		Atualizar();
		AbaSelecionada?.Invoke(indice);
	}

	private void Atualizar()
	{
		for (var i = 0; i < _abas.Count; i++)
		{
			var ativa = i == Selecionado;
			_abas[i].BackgroundColor = ativa ? Colors.White : Colors.Transparent;

			var texto = (Label)_abas[i].Content!;
			texto.TextColor = ativa ? Colors.Black : Color.FromArgb("#555555");
			texto.FontAttributes = ativa ? FontAttributes.Bold : FontAttributes.None;
			texto.FontSize = 13 * _fator;
		}
	}
}
