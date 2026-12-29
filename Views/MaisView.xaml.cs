using PegadaMVM.Idiomas;
using PegadaMVM.ViewModels;

namespace PegadaMVM.Views;

/// <summary>Menu da aba Mais: Comunicacao e os sites da Pegada.</summary>
public partial class MaisView : ContentView
{
	public MaisView()
	{
		InitializeComponent();
		Adicionar("MaisMenuComunicacao", Abas.Comunicacao);
		Adicionar("MaisMenuRepresentante", Abas.Representante);
		Adicionar("MaisMenuAcervoDigital", Abas.AcervoDigital);
		Adicionar("MaisMenuUniversidade", Abas.Universidade);
	}

	private void Adicionar(string texto, string aba)
	{
		var linha = new Grid { Padding = new Thickness(45, 12, 15, 12), BackgroundColor = Colors.White };
		linha.Add(new Label { Text = Traducao.Instancia[texto], FontSize = 18, TextColor = Color.FromArgb("#333333"), VerticalOptions = LayoutOptions.Center });
		linha.Add(new Label { Text = "›", FontSize = 22, TextColor = Color.FromArgb("#999999"), HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center });

		var toque = new TapGestureRecognizer();
		toque.Tapped += (_, _) => (BindingContext as MainTabsViewModel)?.SelecionarTabCommand.Execute(aba);
		linha.GestureRecognizers.Add(toque);
		Lista.Add(linha);
	}
}
