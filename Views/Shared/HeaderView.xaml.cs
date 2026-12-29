using System.ComponentModel;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views.Shared;

/// <summary>Cabecalho com os frames do PegadaIOS (base de 1024 pontos) proporcionais a largura da tela.</summary>
public partial class HeaderView : ContentView
{
	private const double LarguraBase = 1024;
	private const double AlturaBase = 56;

	/// <summary>Folga acima dos itens, como no PegadaMV.</summary>
	private const double EspacoTopo = 8;

	/// <summary>Sem o nome do cliente embaixo, o botao Atendimento desce para ficar centralizado.</summary>
	private const double RecuoSemAtendimento = 7.5;

	private readonly List<(View View, Rect Frame, double Fonte)> _itens;
	private MainTabsViewModel? _viewModel;
	private double _larguraAplicada;

	public HeaderView()
	{
		InitializeComponent();
		_itens = Quadro.Children.OfType<View>()
			.Select(v => (v, AbsoluteLayout.GetLayoutBounds(v), (v as Label)?.FontSize ?? 0))
			.ToList();
	}

	protected override void OnBindingContextChanged()
	{
		base.OnBindingContextChanged();
		if (_viewModel is not null)
			_viewModel.PropertyChanged -= AoMudarViewModel;

		_viewModel = BindingContext as MainTabsViewModel;
		if (_viewModel is not null)
			_viewModel.PropertyChanged += AoMudarViewModel;
	}

	private void AoMudarViewModel(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(MainTabsViewModel.TemAtendimento))
			Posicionar();
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		if (width <= 0 || width == _larguraAplicada)
			return;

		_larguraAplicada = width;
		Posicionar();
	}

	private void Posicionar()
	{
		if (_larguraAplicada <= 0)
			return;

		var escala = _larguraAplicada / LarguraBase;
		HeightRequest = (AlturaBase + EspacoTopo) * escala;

		foreach (var (view, frame, fonte) in _itens)
		{
			var recuo = view == BotaoAtendimento && _viewModel?.TemAtendimento != true ? RecuoSemAtendimento : 0;
			AbsoluteLayout.SetLayoutBounds(view, new Rect(
				frame.X * escala,
				(frame.Y + EspacoTopo + recuo) * escala,
				frame.Width * escala,
				frame.Height * escala));

			if (view is Label label)
				label.FontSize = fonte * escala;
		}
	}
}
