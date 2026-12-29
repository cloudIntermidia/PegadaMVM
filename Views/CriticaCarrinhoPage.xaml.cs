using PegadaMVM.Models;
using PegadaMVM.Services;

namespace PegadaMVM.Views;

/// <summary>Criticas que o servidor devolveu para um carrinho transmitido.</summary>
public partial class CriticaCarrinhoPage : ContentPage
{
	private static readonly Color CorCabecalho = Color.FromArgb("#D8D8D8");

	public CriticaCarrinhoPage(Carrinho carrinho, IEnumerable<CriticaCarrinho> criticas)
	{
		InitializeComponent();
		Identificacao.Text = $"Carrinho: {carrinho.CodCarrinho}\nCliente: {carrinho.NomeFantasia}";
		Preencher(Cabecalho, CorCabecalho, FontAttributes.Bold, "Seq. Crítica", "Crítica", "Item Carrinho", "Grade Item Carrinho");
		foreach (var critica in criticas)
		{
			var linha = new Grid { MinimumHeightRequest = 50, ColumnSpacing = 1, ColumnDefinitions = [new(70), new(GridLength.Star), new(80), new(120)] };
			Preencher(linha, Colors.White, FontAttributes.None, critica.SeqCritica.ToString(), critica.Critica, critica.CodItemCarrinho, critica.CodGradeItemCarrinho);
			Linhas.Add(linha);
		}
	}

	private static void Preencher(Grid linha, Color fundo, FontAttributes atributos, params string?[] textos)
	{
		for (var i = 0; i < textos.Length; i++)
			linha.Add(new Label
			{
				Text = textos[i],
				FontSize = 13,
				FontAttributes = atributos,
				TextColor = Colors.Black,
				BackgroundColor = fundo,
				Padding = 4,
				HorizontalTextAlignment = TextAlignment.Center,
				VerticalTextAlignment = TextAlignment.Center,
			}, i);
	}

	private async void AoVoltar(object? sender, EventArgs e) => await Dialogo.FecharModalAsync();
}
