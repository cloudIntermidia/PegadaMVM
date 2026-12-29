namespace PegadaMVM.Behaviors;

/// <summary>
/// Toque e toque longo no mesmo elemento. Usa o gesto de cada plataforma, que nao confunde toques rapidos seguidos
/// com um toque longo.
/// </summary>
public static class ToqueLongo
{
	public static void Adicionar(View view, Action toque, Action toqueLongo)
	{
		var gesto = new TapGestureRecognizer();
		gesto.Tapped += (_, _) => toque();
		view.GestureRecognizers.Add(gesto);

		view.HandlerChanged += (_, _) =>
		{
#if IOS
			if (view.Handler?.PlatformView is UIKit.UIView nativa)
			{
				nativa.UserInteractionEnabled = true;
				nativa.AddGestureRecognizer(new UIKit.UILongPressGestureRecognizer(g =>
				{
					if (g.State == UIKit.UIGestureRecognizerState.Began)
						toqueLongo();
				}));
			}
#elif ANDROID
			if (view.Handler?.PlatformView is Android.Views.View nativa)
				nativa.LongClick += (_, _) => toqueLongo();
#elif WINDOWS
			if (view.Handler?.PlatformView is Microsoft.UI.Xaml.UIElement nativa)
			{
				nativa.IsHoldingEnabled = true;
				nativa.Holding += (_, e) =>
				{
					if (e.HoldingState == Microsoft.UI.Input.HoldingState.Started)
						toqueLongo();
				};
				nativa.RightTapped += (_, _) => toqueLongo();
			}
#endif
		};
	}
}
