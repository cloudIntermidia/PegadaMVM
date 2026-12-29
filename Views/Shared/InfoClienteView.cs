using System.Windows.Input;
using PegadaMVM.Models;

namespace PegadaMVM.Views.Shared;

/// <summary>
/// Popup "Informacoes" do cliente (InfoClienteView do PegadaMV): frames da tela do PegadaIOS, de 520x482,
/// ampliados. Aparece quando Info recebe um cliente. Os rotulos sao fixos em portugues, como no PegadaMV.
/// </summary>
public class InfoClienteView : ContentView
{
	private const double Escala = 1.3;
	private const double Largura = 520;
	private const double Altura = 482;
	private const double AlturaBarra = 42;
	private const double AlturaLinha = 18;

	public static readonly BindableProperty InfoProperty =
		BindableProperty.Create(nameof(Info), typeof(InfoCliente), typeof(InfoClienteView), null,
			propertyChanged: (view, _, _) => ((InfoClienteView)view).Exibir());

	public static readonly BindableProperty FecharCommandProperty =
		BindableProperty.Create(nameof(FecharCommand), typeof(ICommand), typeof(InfoClienteView));

	private readonly AbsoluteLayout _quadro = new();

	public InfoClienteView()
	{
		IsVisible = false;

		var fundo = new BoxView { Color = Color.FromArgb("#80000000") };
		AoTocar(fundo);

		Content = new Grid
		{
			fundo,
			new Border
			{
				BackgroundColor = Color.FromArgb("#E6EAF0"),
				Stroke = Colors.Transparent,
				StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
				Padding = 0,
				WidthRequest = Largura * Escala,
				HeightRequest = Altura * Escala,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
				Content = _quadro,
			},
		};
	}

	public InfoCliente? Info
	{
		get => (InfoCliente?)GetValue(InfoProperty);
		set => SetValue(InfoProperty, value);
	}

	public ICommand? FecharCommand
	{
		get => (ICommand?)GetValue(FecharCommandProperty);
		set => SetValue(FecharCommandProperty, value);
	}

	private void AoTocar(View view)
	{
		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) => FecharCommand?.Execute(null);
		view.GestureRecognizers.Add(toque);
	}

	private void Exibir()
	{
		IsVisible = Info is not null;
		_quadro.Clear();
		if (Info is not { } c)
			return;

		Posicionar(new BoxView { Color = Color.FromArgb("#F5F5F5") }, 0, 0, Largura, AlturaBarra);
		var voltar = Texto("Voltar", 12, 0, 80, AlturaBarra, 17);
		voltar.TextColor = Color.FromArgb("#6589EB");
		AoTocar(voltar);
		Texto("Informações", 0, 0, Largura, AlturaBarra, 17, TextAlignment.Center).InputTransparent = true;
		AoTocar(Posicionar(new BoxView { Color = Colors.Transparent }, 0, 0, 100, AlturaBarra));

		Campo("Razão Social:", 6, 48, c.RazaoSocial, 103, 401);
		Campo("Nome Fantasia:", 6, 68, c.NomeFantasia, 111, 227);
		Campo("Cód Cliente:", 355, 68, c.CodPessoaCliente, 444, 70);
		Campo("CNPJ:", 6, 88, c.CnpjTexto, 80, 171);
		Campo("IE:", 269, 88, c.InscricaoEstadual, 292, 212);
		Campo("Rede:", 6, 117, c.Rede, 47, 214);
		Campo("Contato:", 269, 117, c.Contato, 333, 171);
		Campo("Representante:", 6, 137, c.Representante, 107, 397);
		Campo("Telefone:", 7, 157, c.Telefone1Texto, 80, 180);
		Campo("Telefone 2:", 269, 157, c.Telefone2Texto, 346, 158);
		Campo("E-mail:", 7, 177, c.Email, 56, 448);
		Campo("Email NFE:", 7, 197, c.EmailNFE, 107, 405);
		Campo("Endereço:", 6, 217, c.Endereco, 76, 430);
		Campo("Complemento:", 6, 237, c.Complemento, 107, 144);
		Campo("Bairro:", 262, 237, c.Bairro, 320, 184);
		Campo("Cidade:", 6, 257, c.Cidade, 61, 321);
		Texto("UF:", 390, 257, 80, AlturaLinha, alinhamento: TextAlignment.End);
		Texto(c.UF, 475, 257, 40);
		Campo("CEP:", 7, 278, c.CepTexto, 73, 184);
		Campo("Credito Liberado:", 7, 308, c.CreditoLiberadoTexto, 126, 184);
		Campo("Usa Classe Risco:", 7, 328, c.UsaClasseRiscoTexto, 128, 184);
		Texto("Classe de Risco:", 7, 351, 92, AlturaLinha, 11.5);
		Texto(c.DescricaoClasseRisco, 100, 346, 412, 28, 11.5).MaxLines = 2;
		// "Situacao Comercial" fica sem valor tambem no PegadaIOS.
		Texto("Situação Comercial:", 7, 375, 134);
		Campo("Situação:", 6, 395, c.SituacaoTexto, 75, 368);
		CampoLimite("Limite de Cred .Grupo - Fat:", 7, 415, c.LimiteCreditoTexto, 144);
		CampoLimite("Limite de Cred. Grupo - Ped:", 259, 415, c.LimiteCreditoGrupoTexto, 390);
		CampoLimite("Limite de Cred. Cliente - Ped:", 7, 434, c.LimiteTotalTexto, 144);
		CampoLimite("Limite de Cred. Cliente - Fat:", 259, 434, c.LimiteFaturamentoTexto, 390);
		Campo("Ultima Atualização:", 6, 455, c.UltimaAtualizacao, 139, 368);
	}

	private void Campo(string rotulo, double xRotulo, double y, string? valor, double xValor, double largura)
	{
		Texto(rotulo, xRotulo, y, xValor - xRotulo);
		Texto(valor, xValor, y, largura);
	}

	private void CampoLimite(string rotulo, double xRotulo, double y, string valor, double xValor)
	{
		Texto(rotulo, xRotulo, y, xValor - xRotulo, AlturaLinha, 10).LineBreakMode = LineBreakMode.NoWrap;
		Texto(valor, xValor, y, 114);
	}

	private Label Texto(string? texto, double x, double y, double largura, double altura = AlturaLinha, double fonte = 14, TextAlignment alinhamento = TextAlignment.Start) =>
		Posicionar(new Label
		{
			Text = texto?.Trim(),
			FontSize = fonte * Escala,
			FontFamily = "RobotoRegular",
			TextColor = Colors.Black,
			LineBreakMode = LineBreakMode.TailTruncation,
			HorizontalTextAlignment = alinhamento,
			VerticalTextAlignment = TextAlignment.Center,
		}, x, y, largura, altura);

	private T Posicionar<T>(T view, double x, double y, double largura, double altura) where T : View
	{
		AbsoluteLayout.SetLayoutBounds(view, new Rect(x * Escala, y * Escala, largura * Escala, altura * Escala));
		_quadro.Add(view);
		return view;
	}
}
