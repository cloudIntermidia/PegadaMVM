using PegadaMVM.Behaviors;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Controls;

/// <summary>
/// Grade da linha selecionada (GradePEViewController do PegadaIOS). Por caixa: BR | tamanhos | Qtd | Caixas | T. Pares |
/// Cx. Solic, com o cabecalho parado enquanto as caixas rolam. Avulso: o saldo de cada tamanho e, embaixo, os pares pedidos.
/// </summary>
public class TabelaProntaEntrega : ContentView
{
	private const double Recuo = 5;
	private const double ColunaPais = 36;
	private const double ColunaCalculadora = 40;
	private const double ColunaTotalAvulso = 100;
	private const double MaximoTamanho = 45;
	private const double AlturaCabecalho = 30;

	/// <summary>Qtd, Caixas, T. Pares e Cx. Solic.</summary>
	private static readonly double[] ColunasFixas = [80, 80, 100, 100];

	private static readonly Color CorCabecalho = Color.FromArgb("#555555");
	private static readonly Color CorSelecionada = Color.FromArgb("#CCCCCC");

	private readonly ProntaEntregaViewModel _viewModel;
	private readonly Image _calculadora;
	private double _largura;

	public TabelaProntaEntrega(ProntaEntregaViewModel viewModel)
	{
		_viewModel = viewModel;
		_calculadora = CriarCalculadora();

		viewModel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(ProntaEntregaViewModel.Grade))
				Montar();
		};
		SizeChanged += (_, _) =>
		{
			if (Math.Abs(Width - _largura) < 1)
				return;

			_largura = Width;
			Montar();
		};
	}

	private void Montar()
	{
		// A calculadora e a mesma em todas as montagens: precisa sair da anterior antes de entrar na nova.
		(_calculadora.Parent as Grid)?.Remove(_calculadora);
		if (_viewModel.Grade is not { } grade || _largura <= 0)
		{
			Content = null;
			return;
		}

		var tabela = grade.EhAvulso ? MontarAvulso(grade) : MontarCaixas(grade);
		var tudo = new Grid { ColumnDefinitions = [new(GridLength.Star), new(ColunaCalculadora)] };
		tudo.Add(tabela, 0);
		tudo.Add(_calculadora, 1);
		Content = tudo;
	}

	// ------------------------------------------------------------------ Por caixa

	private Grid MontarCaixas(GradeProntaEntrega grade)
	{
		var tamanhos = grade.Tamanhos.Count;
		var livre = _largura - ColunaCalculadora - 2 * Recuo - ColunaPais - ColunasFixas.Sum() - (tamanhos + ColunasFixas.Length + 1);
		var colunas = Colunas(livre, tamanhos, ColunasFixas);
		var primeiraFixa = tamanhos + 2;

		var cabecalho = new Grid { ColumnDefinitions = colunas(), ColumnSpacing = 1, RowSpacing = 1, Padding = new Thickness(Recuo, 0, Recuo, 1) };
		var linha = 0;
		if (grade.Estrangeiro)
		{
			// O tamanho brasileiro fica em cima do tamanho do pais do cliente; as colunas fixas so na linha de baixo.
			cabecalho.RowDefinitions = [new(24), new(26)];
			MontarTamanhos(cabecalho, 0, "BR", grade.Tamanhos.Select(t => t.Descricao));
			linha = 1;
		}
		else
		{
			cabecalho.RowDefinitions = [new(AlturaCabecalho)];
		}

		MontarTamanhos(cabecalho, linha, grade.Estrangeiro ? "EX" : "BR", grade.Tamanhos.Select(t => grade.Estrangeiro ? t.DescricaoPais : t.Descricao));
		string[] titulos = ["ProntaEntregaGradeQtd", "ProntaEntregaGradeCaixas", "ProntaEntregaGradeTotalPares", "ProntaEntregaGradeCaixasSolic"];
		for (var i = 0; i < titulos.Length; i++)
			cabecalho.Add(Cabecalho(Traducao.Instancia[titulos[i]]), primeiraFixa + i, linha);

		var linhas = new VerticalStackLayout { Padding = new Thickness(0, 10, 0, 0) };
		foreach (var caixa in grade.Caixas)
			linhas.Add(CriarLinha(caixa, colunas(), primeiraFixa));

		var tabela = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
		tabela.Add(cabecalho);
		tabela.Add(new ScrollView { Content = linhas }, 0, 1);
		return tabela;
	}

	private Grid CriarLinha(CaixaPE caixa, ColumnDefinitionCollection colunas, int primeiraFixa)
	{
		var linha = new Grid { HeightRequest = 40, ColumnDefinitions = colunas, ColumnSpacing = 1, Padding = new Thickness(Recuo, 0), BackgroundColor = Colors.White };

		// O toque em qualquer ponto escolhe a linha para o teclado; so o Cx. Solic soma.
		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) => _viewModel.Editor.Selecionar(caixa.Solicitado);
		linha.GestureRecognizers.Add(toque);

		for (var i = 0; i < caixa.Pares.Count; i++)
			linha.Add(Texto(caixa.Pares[i]?.ToString()), i + 1);

		linha.Add(Texto(Numero(caixa.ParesCaixa)), primeiraFixa);
		linha.Add(Texto(caixa.QtdCaixas.ToString()), primeiraFixa + 1);
		linha.Add(Texto(Numero(caixa.ParesCaixa * caixa.QtdCaixas)), primeiraFixa + 2);
		linha.Add(CriarQuantidade(caixa.Solicitado, 16), primeiraFixa + 3);
		return linha;
	}

	private static string Numero(decimal valor) => valor.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);

	// ------------------------------------------------------------------ Avulso

	private Grid MontarAvulso(GradeProntaEntrega grade)
	{
		var tamanhos = grade.Avulso.Count;
		var livre = _largura - ColunaCalculadora - 2 * Recuo - ColunaPais - ColunaTotalAvulso - (tamanhos + 2);
		var total = tamanhos + 2;
		var pais = grade.Estrangeiro ? "EX" : "BR";
		var tabela = new Grid
		{
			ColumnDefinitions = Colunas(livre, tamanhos, [ColunaTotalAvulso])(),
			RowDefinitions = [new(AlturaCabecalho), new(40), new(20), new(30), new(48)],
			ColumnSpacing = 1,
			Padding = new Thickness(Recuo, 0),
			VerticalOptions = LayoutOptions.Start,
		};

		foreach (var linha in new[] { 0, 3 })
		{
			MontarTamanhos(tabela, linha, pais, grade.Avulso.Select(t => t.Descricao));
			tabela.Add(Cabecalho(Traducao.Instancia["ProntaEntregaGradeTotalPares"]), total, linha);
		}

		for (var i = 0; i < tamanhos; i++)
		{
			tabela.Add(Texto(grade.Avulso[i].Maximo?.ToString()), i + 1, 1);
			tabela.Add(CriarQuantidade(grade.Avulso[i], 18), i + 1, 4);
		}

		tabela.Add(Texto(grade.SaldoAvulso.ToString()), total, 1);

		var pedidos = Texto(null, 18);
		pedidos.BindingContext = _viewModel;
		pedidos.SetBinding(Label.TextProperty, new Binding(nameof(ProntaEntregaViewModel.TotalSolicitadoAvulso)));
		tabela.Add(pedidos, total, 4);
		return tabela;
	}

	// ------------------------------------------------------------------ Pecas

	/// <summary>
	/// Pais | tamanhos | folga | fixas. Cada grid precisa da sua colecao, com as mesmas medidas, para as linhas ficarem
	/// embaixo do cabecalho.
	/// </summary>
	private static Func<ColumnDefinitionCollection> Colunas(double livre, int tamanhos, double[] fixas)
	{
		var largura = tamanhos == 0 ? 0 : Math.Max(0, Math.Min(MaximoTamanho, Math.Floor(livre / tamanhos)));
		return () =>
		{
			var colunas = new ColumnDefinitionCollection { new(ColunaPais) };
			for (var i = 0; i < tamanhos; i++)
				colunas.Add(new ColumnDefinition(largura));
			colunas.Add(new ColumnDefinition(GridLength.Star));
			foreach (var fixa in fixas)
				colunas.Add(new ColumnDefinition(fixa));
			return colunas;
		};
	}

	/// <summary>Pais, tamanhos e a folga ate as colunas fixas, no mesmo fundo escuro.</summary>
	private static void MontarTamanhos(Grid destino, int linha, string pais, IEnumerable<string?> tamanhos)
	{
		var coluna = 0;
		destino.Add(Cabecalho(pais), coluna++, linha);
		foreach (var tamanho in tamanhos)
			destino.Add(Cabecalho(tamanho), coluna++, linha);
		destino.Add(new BoxView { Color = CorCabecalho }, coluna, linha);
	}

	private static Label Cabecalho(string? texto) => new RotuloAjustavel
	{
		Text = texto,
		FontSize = 17,
		TextColor = Colors.White,
		BackgroundColor = CorCabecalho,
		MaxLines = 1,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
	};

	private static Label Texto(string? texto, double fonte = 17) => new RotuloAjustavel
	{
		Text = texto,
		FontSize = fonte,
		TextColor = Colors.Black,
		MaxLines = 1,
		InputTransparent = true,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalTextAlignment = TextAlignment.Center,
	};

	private Label CriarQuantidade(GradeTamanho quantidade, double fonte)
	{
		var celula = Texto(null, fonte);
		celula.InputTransparent = false;
		celula.BackgroundColor = Colors.White;
		celula.BindingContext = quantidade;
		celula.SetBinding(Label.TextProperty, new Binding(nameof(GradeTamanho.Qtd)));
		celula.Triggers.Add(new DataTrigger(typeof(Label))
		{
			Binding = new Binding(nameof(GradeTamanho.Selecionado)),
			Value = true,
			Setters = { new Setter { Property = BackgroundColorProperty, Value = CorSelecionada } },
		});
		ToqueLongo.Adicionar(celula, () => _viewModel.Editor.TocarCommand.Execute(quantidade), () => _viewModel.Editor.ZerarCommand.Execute(quantidade));
		return celula;
	}

	private Image CriarCalculadora()
	{
		var icone = new Image
		{
			Source = "icon_calculadora.png",
			WidthRequest = 30,
			HeightRequest = 30,
			Margin = new Thickness(0, 15, 0, 0),
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Start,
		};
		icone.GestureRecognizers.Add(new TapGestureRecognizer { Command = _viewModel.Editor.AlternarTecladoCommand });
		return icone;
	}
}
