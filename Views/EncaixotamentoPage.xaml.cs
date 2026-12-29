using PegadaMVM.Behaviors;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class EncaixotamentoPage : ContentPage
{
	private const double LarguraQuantidade = 120;
	private const double LarguraTamanho = 50;
	private const double LarguraLixeira = 60;
	private const double AlturaLinha = 40;

	private readonly EncaixotamentoViewModel _viewModel;

	public EncaixotamentoPage(EncaixotamentoViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;

		AreaCabecalho.Content = MontarLinha(
			CriarTexto(Traducao.Instancia["EncaixotamentoHeaderQtdCorrugados"], Colors.White),
			CriarTexto(Traducao.Instancia["EncaixotamentoHeaderQtdPares"], Colors.White),
			viewModel.Tamanhos.Select(t => (View)CriarTexto(t.Descricao, Colors.White)));

		viewModel.Caixas.CollectionChanged += (_, _) => MontarCaixas();
		viewModel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(EncaixotamentoViewModel.Totais))
				MontarTotais();
		};
		MontarCaixas();
		MontarTotais();
	}

	private void MontarCaixas()
	{
		AreaCaixas.Children.Clear();
		foreach (var caixa in _viewModel.Caixas)
		{
			var pares = CriarTexto(null, Colors.Black);
			pares.BindingContext = caixa;
			pares.SetBinding(Label.TextProperty, new Binding(nameof(CaixaEncaixotamento.Pares)));

			var linha = MontarLinha(CriarTexto(caixa.Quantidade.ToString(), Colors.Black), pares, caixa.Grades.Select(CriarCelula));
			linha.Add(CriarLixeira(caixa), linha.ColumnDefinitions.Count - 1);
			AreaCaixas.Add(linha);
		}
	}

	private void MontarTotais() => AreaTotais.Content = MontarLinha(
		CriarTexto(_viewModel.TotalCaixas.ToString(), Colors.White),
		CriarTexto(_viewModel.TotalPares.ToString(), Colors.White),
		_viewModel.Totais.Select(t => (View)CriarTexto(t.ToString(), Colors.White)));

	private static Grid MontarLinha(View quantidade, View pares, IEnumerable<View> tamanhos)
	{
		var linha = new Grid { HeightRequest = AlturaLinha, ColumnDefinitions = [new(LarguraQuantidade), new(LarguraQuantidade)] };
		linha.Add(quantidade);
		linha.Add(pares, 1);
		foreach (var tamanho in tamanhos)
		{
			// A coluna vem antes: o Add cria uma coluna proporcional quando ela ainda nao existe.
			linha.ColumnDefinitions.Add(new ColumnDefinition(LarguraTamanho));
			linha.Add(tamanho, linha.ColumnDefinitions.Count - 1);
		}

		linha.ColumnDefinitions.Add(new ColumnDefinition(LarguraLixeira));
		return linha;
	}

	private static Label CriarTexto(string? texto, Color cor) => new()
	{
		Text = texto,
		TextColor = cor,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
	};

	private View CriarCelula(GradeTamanho tamanho)
	{
		var celula = CriarTexto(null, Colors.Black);
		celula.BackgroundColor = Colors.Transparent;
		celula.BindingContext = tamanho;
		celula.SetBinding(Label.TextProperty, new Binding(nameof(GradeTamanho.Qtd)));
		celula.Triggers.Add(new DataTrigger(typeof(Label))
		{
			Binding = new Binding(nameof(GradeTamanho.Selecionado)),
			Value = true,
			Setters = { new Setter { Property = BackgroundColorProperty, Value = Color.FromArgb("#CCCCCC") } },
		});
		ToqueLongo.Adicionar(celula, () => _viewModel.Editor.TocarCommand.Execute(tamanho), () => _viewModel.Editor.ZerarCommand.Execute(tamanho));
		return celula;
	}

	private Image CriarLixeira(CaixaEncaixotamento caixa) => new()
	{
		Source = "icon_lixeira.png",
		HeightRequest = 25,
		WidthRequest = 25,
		HorizontalOptions = LayoutOptions.Center,
		VerticalOptions = LayoutOptions.Center,
		GestureRecognizers = { new TapGestureRecognizer { Command = _viewModel.RemoverCaixaCommand, CommandParameter = caixa } },
	};
}
