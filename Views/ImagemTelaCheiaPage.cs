namespace PegadaMVM.Views;

/// <summary>Uma imagem na tela inteira; qualquer toque fecha.</summary>
public class ImagemTelaCheiaPage : ContentPage
{
	public ImagemTelaCheiaPage(ImageSource fonte)
	{
		BackgroundColor = Colors.White;
		var toque = new TapGestureRecognizer();
		toque.Tapped += async (_, _) => await Navigation.PopModalAsync();
		var quadro = new Grid { new Image { Source = fonte, Aspect = Aspect.AspectFit, Margin = 10, InputTransparent = true } };
		quadro.GestureRecognizers.Add(toque);
		Content = quadro;
	}
}
