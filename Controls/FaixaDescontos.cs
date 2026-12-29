using PegadaMVM.Idiomas;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Controls;

/// <summary>Financeiro, niveis 2 a 5 e total do item, numa faixa cinza de 690 x 48.</summary>
public class FaixaDescontos : Grid
{
	private static readonly string[] Rotulos = ["Financeiro", "Nivel2", "Nivel3", "Nivel4", "Nivel5", "Total"];

	public FaixaDescontos()
	{
		BackgroundColor = Color.FromArgb("#EDEDED");
		ColumnDefinitions = [new(96), new(36), new(62), new(36), new(62), new(36), new(62), new(36), new(62), new(36), new(54), new(GridLength.Star)];
	}

	public DescontosItem? Descontos
	{
		set
		{
			Children.Clear();
			for (var i = 0; value is not null && i < Rotulos.Length; i++)
			{
				this.Add(CriarTexto(Traducao.Instancia[$"DescontoItemLbl{Rotulos[i]}"], TextAlignment.End), i * 2);
				this.Add(CriarTexto(value.Valores[i], TextAlignment.Center), i * 2 + 1);
			}
		}
	}

	private static RotuloAjustavel CriarTexto(string texto, TextAlignment alinhamento) => new()
	{
		Text = texto,
		FontSize = 13,
		TextColor = Colors.Black,
		MaxLines = 1,
		HorizontalTextAlignment = alinhamento,
		VerticalTextAlignment = TextAlignment.Center,
	};
}
