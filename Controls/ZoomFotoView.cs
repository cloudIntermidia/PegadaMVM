using System.Windows.Input;

namespace PegadaMVM.Controls;

/// <summary>
/// Foto ampliada: pinca ate 4x, toque duplo 2,5x. A foto nao se arrasta nem sai da area. Deslizar (sem ampliacao) troca
/// a foto e um toque simples fecha.
/// </summary>
public class ZoomFotoView : ContentView
{
	private const double Maximo = 4;
	private const double ToqueDuplo = 2.5;
	private static readonly TimeSpan EsperaToqueDuplo = TimeSpan.FromMilliseconds(300);
	private static readonly TimeSpan IntervaloTroca = TimeSpan.FromMilliseconds(400);

	public static readonly BindableProperty FonteProperty =
		BindableProperty.Create(nameof(Fonte), typeof(ImageSource), typeof(ZoomFotoView), propertyChanged: (z, _, nova) => ((ZoomFotoView)z).Exibir((ImageSource?)nova));

	public static readonly BindableProperty TrocarCommandProperty =
		BindableProperty.Create(nameof(TrocarCommand), typeof(ICommand), typeof(ZoomFotoView));

	public static readonly BindableProperty FecharCommandProperty =
		BindableProperty.Create(nameof(FecharCommand), typeof(ICommand), typeof(ZoomFotoView));

	private readonly Image _foto = new() { Aspect = Aspect.AspectFit, InputTransparent = true };
	private double _escalaInicial = 1;
	private DateTime _ultimoToque;
	private DateTime _ultimaTroca;

	public ZoomFotoView()
	{
		var area = new Grid { BackgroundColor = Colors.White, IsClippedToBounds = true, Children = { _foto } };

		var pinca = new PinchGestureRecognizer();
		pinca.PinchUpdated += AoPincar;
		area.GestureRecognizers.Add(pinca);

		var toque = new TapGestureRecognizer();
		toque.Tapped += async (_, e) => await AoTocarAsync(e.GetPosition(area));
		area.GestureRecognizers.Add(toque);

		AdicionarTroca(area, SwipeDirection.Left, "1");
		AdicionarTroca(area, SwipeDirection.Right, "-1");
		Content = area;
	}

	public ImageSource? Fonte
	{
		get => (ImageSource?)GetValue(FonteProperty);
		set => SetValue(FonteProperty, value);
	}

	/// <summary>Recebe "1" (proxima) ou "-1" (anterior).</summary>
	public ICommand? TrocarCommand
	{
		get => (ICommand?)GetValue(TrocarCommandProperty);
		set => SetValue(TrocarCommandProperty, value);
	}

	public ICommand? FecharCommand
	{
		get => (ICommand?)GetValue(FecharCommandProperty);
		set => SetValue(FecharCommandProperty, value);
	}

	private void Exibir(ImageSource? fonte)
	{
		_foto.Source = fonte;
		_foto.Scale = 1;
	}

	private void AdicionarTroca(View area, SwipeDirection direcao, string passo)
	{
		var gesto = new SwipeGestureRecognizer { Direction = direcao, Threshold = 50 };
		gesto.Swiped += (_, _) =>
		{
			// O mesmo gesto pode avisar duas vezes.
			if (_foto.Scale > 1 || DateTime.UtcNow - _ultimaTroca < IntervaloTroca)
				return;

			_ultimaTroca = DateTime.UtcNow;
			TrocarCommand?.Execute(passo);
		};
		area.GestureRecognizers.Add(gesto);
	}

	private void AoPincar(object? sender, PinchGestureUpdatedEventArgs e)
	{
		switch (e.Status)
		{
			case GestureStatus.Started:
				_escalaInicial = _foto.Scale;
				Ancorar(e.ScaleOrigin);
				break;
			case GestureStatus.Running:
				_escalaInicial *= e.Scale;
				_foto.Scale = Math.Clamp(_escalaInicial, 1, Maximo);
				break;
		}
	}

	/// <summary>Amplia a partir do ponto tocado; a ancora dentro da foto a mantem presa na area.</summary>
	private void Ancorar(Point origem)
	{
		if (_foto.Scale > 1)
			return;

		_foto.AnchorX = Math.Clamp(origem.X, 0, 1);
		_foto.AnchorY = Math.Clamp(origem.Y, 0, 1);
	}

	/// <summary>O toque simples espera para saber se nao e o primeiro de um duplo.</summary>
	private async Task AoTocarAsync(Point? posicao)
	{
		var agora = DateTime.UtcNow;
		if (agora - _ultimoToque < EsperaToqueDuplo)
		{
			_ultimoToque = default;
			if (posicao is { } p && Width > 0 && Height > 0)
				Ancorar(new Point(p.X / Width, p.Y / Height));
			await _foto.ScaleTo(_foto.Scale > 1 ? 1 : ToqueDuplo, 200);
			return;
		}

		_ultimoToque = agora;
		await Task.Delay(EsperaToqueDuplo);
		if (_ultimoToque == agora)
			FecharCommand?.Execute(null);
	}
}
