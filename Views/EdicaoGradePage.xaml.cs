using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class EdicaoGradePage : ContentPage
{
	private const double Largura = 70;
	private const double AlturaAvulso = 347;

	private readonly EdicaoGradeViewModel _viewModel;

	public EdicaoGradePage(EdicaoGradeViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;

		if (viewModel.Avulso)
			Quadro.HeightRequest = AlturaAvulso;
		foreach (var tamanho in viewModel.Grade)
			Colunas.Add(CriarColuna(tamanho));
	}

	/// <summary>"+", tamanho, quantidade, estoque maximo (so avulso) e "-".</summary>
	private AbsoluteLayout CriarColuna(GradeTamanho tamanho)
	{
		var quantidade = CriarTexto(null, "#D9D9D9", Colors.Black, 17);
		quantidade.BindingContext = tamanho;
		quantidade.SetBinding(Label.TextProperty, new Binding(nameof(GradeTamanho.Qtd)));

		var coluna = new AbsoluteLayout { WidthRequest = Largura, HeightRequest = 173 };
		Colocar(coluna, CriarBotao("+", _viewModel.AumentarCommand, tamanho), new Rect(5, 5, 60, 35));
		Colocar(coluna, CriarTexto(tamanho.Descricao, "#808080", Colors.White, 17), new Rect(0, 42, Largura, 30));
		Colocar(coluna, quantidade, new Rect(0, 73, Largura, 30));
		if (_viewModel.Avulso)
			Colocar(coluna, CriarTexto(tamanho.Maximo?.ToString(), "#F2F2F2", Color.FromArgb("#555555"), 15), new Rect(0, 104, Largura, 30));
		Colocar(coluna, CriarBotao("-", _viewModel.DiminuirCommand, tamanho), new Rect(5, _viewModel.Avulso ? 136 : 105, 60, 35));
		return coluna;
	}

	private static void Colocar(AbsoluteLayout coluna, View view, Rect frame)
	{
		AbsoluteLayout.SetLayoutBounds(view, frame);
		coluna.Add(view);
	}

	private static Label CriarTexto(string? texto, string fundo, Color cor, double fonte) => new()
	{
		Text = texto,
		TextColor = cor,
		BackgroundColor = Color.FromArgb(fundo),
		FontSize = fonte,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
	};

	private static Button CriarBotao(string texto, System.Windows.Input.ICommand comando, GradeTamanho tamanho) => new()
	{
		Text = texto,
		Command = comando,
		CommandParameter = tamanho,
		BackgroundColor = Color.FromArgb("#EDEDED"),
		TextColor = Color.FromArgb("#007AFF"),
		FontSize = 22,
		CornerRadius = 6,
		Padding = 0,
		MinimumHeightRequest = 0,
		MinimumWidthRequest = 0,
	};
}
