using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

public partial class LoginPage : ContentPage
{
	private const double MargemTopoTeclado = 40;

	private readonly LoginViewModel _viewModel;
	private bool _quadroSubiu;

	public LoginPage(LoginViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = _viewModel = viewModel;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
#if IOS
		// Esta tela sobe o proprio quadro; o ajuste automatico do MAUI deslocaria tudo de novo.
		Microsoft.Maui.Platform.KeyboardAutoManagerScroll.Disconnect();
#endif
		await _viewModel.CarregarCommand.ExecuteAsync(null);
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
#if IOS
		Microsoft.Maui.Platform.KeyboardAutoManagerScroll.Connect();
#endif
	}

	// Teclado virtual (iPad): ao focar usuario/senha o quadro sobe ate o topo e a logo some; volta
	// quando nenhum dos dois fica com foco. Mesmo comportamento do LoginPage do PegadaMV.
	private void Campo_Focused(object? sender, FocusEventArgs e)
	{
		var deslocamento = MargemTopoTeclado - quadroLogin.Y;
		if (DeviceInfo.Current.Platform != DevicePlatform.iOS || _quadroSubiu || deslocamento >= 0)
			return;

		_quadroSubiu = true;
		_ = imgLogoLogin.FadeTo(0, 150);
		_ = quadroLogin.TranslateTo(0, deslocamento, 250, Easing.CubicOut);
	}

	private async void Campo_Unfocused(object? sender, FocusEventArgs e)
	{
		// Usuario -> Senha tira o foco de um e da ao outro em seguida: nao descer nesse meio-tempo.
		await Task.Delay(150);
		if (!_quadroSubiu || txtUsuario.IsFocused || txtSenha.IsFocused)
			return;

		_quadroSubiu = false;
		_ = quadroLogin.TranslateTo(0, 0, 250, Easing.CubicOut);
		_ = imgLogoLogin.FadeTo(1, 250);
	}
}
