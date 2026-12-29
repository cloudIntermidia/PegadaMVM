using System.ComponentModel;
using PegadaMVM.Behaviors;
using PegadaMVM.Controls;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class ProdutoDetalheView : ContentView
{
	/// <summary>O que sobra do painel do grupo quando recolhido.</summary>
	private const double LarguraGrupoRecolhido = 44;

	private const double FolgaFoto = 6;
	private const double EscalaMinimaFoto = 0.6;

	private readonly ProdutoDetalheViewModel _viewModel;
	private bool _ajusteAgendado;

	public ProdutoDetalheView(ProdutoDetalheViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
		AreaTabela.Content = new TabelaGrade(viewModel);

		EscalaCelula.SetFator(IconesEsquerda, EscalaTela.Fator);
		EscalaCelula.SetFator(AreaDireita, EscalaTela.Fator);
		EscalarPrecos(EscalaTela.Fator);
		EscalarAcoes();
		ConfigurarPainelGrupo();
		ConfigurarAjusteFoto();
	}

	/// <summary>Os precos crescem para cima, porque a coluna de fotos extras comeca logo abaixo deles.</summary>
	private void EscalarPrecos(double fator)
	{
		var altura = Math.Round(21 * fator, 1);
		var topoFotos = 70 + (fator - 1) * 15;
		var topoPvl = topoFotos - altura;
		var topoPreco = topoPvl - altura + 2;

		PrecoDe.FontSize = PrecoPVL.FontSize = Math.Round(12 * fator, 1);
		PrecoPor.FontSize = Math.Round(14 * fator, 1);
		PrecoDe.HeightRequest = PrecoPor.HeightRequest = PrecoPVL.HeightRequest = altura;
		PrecoDe.Margin = new Thickness(0, topoPreco, Math.Round(118 * fator), 0);
		PrecoPor.Margin = new Thickness(0, topoPreco, 17, 0);
		PrecoPVL.Margin = new Thickness(0, topoPvl, 17, 0);
		ColunaFotosExtras.Margin = new Thickness(0, topoFotos, 0, 0);
	}

	private void EscalarAcoes()
	{
		PainelAcoes.Margin = new Thickness(0, 0, EscalaTela.Entre(12, 16), 0);
		LabelAcoes.FontSize = EscalaTela.Entre(18, 21);
		LabelAcoes.HeightRequest = TabelaGrade.AlturaCabecalho;

		var linha = EscalaTela.Entre(44, 46);
		GradeAcoes.ColumnSpacing = EscalaTela.Entre(8, 20);
		GradeAcoes.RowDefinitions = [new(linha), new(linha)];
		GradeAcoes.ColumnDefinitions = [new(EscalaTela.Entre(156, 200)), new(EscalaTela.Entre(112, 160))];
		CampoTipoPedido.FontSize = CampoSemana.FontSize = EscalaTela.Entre(13, 16);
		BotaoIncluir.WidthRequest = EscalaTela.Entre(106, 130);
		BotaoIncluir.HeightRequest = 44;
		BotaoIncluir.FontSize = EscalaTela.Entre(14, 16);
	}

	private void ConfigurarPainelGrupo()
	{
		Adicionar(SwipeDirection.Left, 0);
		Adicionar(SwipeDirection.Right, PainelGrupo.WidthRequest - LarguraGrupoRecolhido);

		void Adicionar(SwipeDirection direcao, double deslocamento)
		{
			var gesto = new SwipeGestureRecognizer { Direction = direcao, Threshold = 50 };
			gesto.Swiped += async (_, _) => await PainelGrupo.TranslateTo(deslocamento, 0, 200, Easing.CubicOut);
			PainelGrupo.GestureRecognizers.Add(gesto);
		}
	}

	#region Tamanho da foto

	private View[] Obstaculos => [IconePromocao, IconeTrofeu, IconeFavorito, IconeNovo, TituloLinha, PrecoDe, PrecoPor, PrecoPVL];

	private void ConfigurarAjusteFoto()
	{
		ImagemPrincipal.SizeChanged += (_, _) => AgendarAjuste();
		foreach (var obstaculo in Obstaculos)
		{
			obstaculo.SizeChanged += (_, _) => AgendarAjuste();
			obstaculo.PropertyChanged += (_, e) =>
			{
				if (e.PropertyName is nameof(IsVisible) or nameof(Label.Text))
					AgendarAjuste();
			};
		}

		_viewModel.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(ProdutoDetalheViewModel.FotoPrincipal))
				AgendarAjuste();
		};
	}

	/// <summary>Junta varios avisos num calculo so, depois do layout.</summary>
	private void AgendarAjuste()
	{
		if (_ajusteAgendado)
			return;

		_ajusteAgendado = true;
		Dispatcher.Dispatch(() =>
		{
			_ajusteAgendado = false;
			AjustarFoto();
		});
	}

	/// <summary>
	/// A maior escala em que a foto desenhada nao encosta nos icones, no titulo da linha nem nos precos. Sem nada no
	/// caminho, cresce ate o fator da tela.
	/// </summary>
	private void AjustarFoto()
	{
		var caixa = ImagemPrincipal.Frame;
		if (caixa.Width <= 0 || caixa.Height <= 0)
			return;

		var desenho = caixa;
		if (_viewModel.FotoPrincipal is { Proporcao: > 0 and var proporcao })
		{
			var largura = Math.Min(caixa.Width, caixa.Height * proporcao);
			var altura = largura / proporcao;
			desenho = new Rect(caixa.Center.X - largura / 2, caixa.Center.Y - altura / 2, largura, altura);
		}

		var areas = Obstaculos.Select(AreaOcupada).Where(a => a.Width > 0 && a.Height > 0).Select(a => a.Inflate(FolgaFoto, FolgaFoto)).ToList();
		var ancora = new Point(caixa.X + caixa.Width * ImagemPrincipal.AnchorX, caixa.Y + caixa.Height * ImagemPrincipal.AnchorY);

		var escala = EscalaTela.Fator;
		while (escala > EscalaMinimaFoto && areas.Any(Ampliar(desenho, ancora, escala).IntersectsWith))
			escala -= 0.01;

		ImagemPrincipal.Scale = Math.Round(Math.Max(EscalaMinimaFoto, escala), 2);
	}

	/// <summary>Do texto, so a parte com letras conta.</summary>
	private static Rect AreaOcupada(View view)
	{
		if (!view.IsVisible || view.Width <= 0)
			return Rect.Zero;

		if (view is not Label label)
			return view.Frame;

		if (string.IsNullOrEmpty(label.Text))
			return Rect.Zero;

		var texto = Math.Min(label.Width, label.Measure(double.PositiveInfinity, double.PositiveInfinity).Width);
		return new Rect(label.Frame.Center.X - texto / 2, label.Y, texto, label.Height);
	}

	private static Rect Ampliar(Rect r, Point ancora, double escala) =>
		new(ancora.X + (r.X - ancora.X) * escala, ancora.Y + (r.Y - ancora.Y) * escala, r.Width * escala, r.Height * escala);

	#endregion
}
