using PegadaMVM.Controls;
using PegadaMVM.Idiomas;

namespace PegadaMVM.Views;

/// <summary>Aba Negocio (NegociosPage do PegadaMV): Pedido, Titulos, Notas e Clientes.</summary>
public class NegocioView : ContentView
{
	private const int AbaTitulos = 1;

	private readonly IServiceProvider _serviceProvider;
	private readonly ContentView _conteudo = new();
	private View[] _telas = [];
	private ControleSegmentado _segmentos = new();

	public NegocioView(IServiceProvider serviceProvider)
	{
		_serviceProvider = serviceProvider;
		BackgroundColor = Colors.White;
		Recomecar();
	}

	/// <summary>Volta a tela de Pedidos vazia, sem filtros.</summary>
	public void Recomecar()
	{
		var titulos = _serviceProvider.GetRequiredService<TitulosView>();
		var notas = _serviceProvider.GetRequiredService<NotasView>();
		_telas = [_serviceProvider.GetRequiredService<PedidoView>(), titulos, notas, _serviceProvider.GetRequiredService<CadastroClienteView>()];
		_segmentos = new ControleSegmentado { Cinza = true, WidthRequest = 900, HeightRequest = 32, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };
		_segmentos.DefinirAbas(new[] { "NegociosSegPedidos", "NegociosSegTitulos", "NegociosSegNotas", "NegociosSegCadastroClientes" }.Select(c => Traducao.Instancia[c]).ToArray());
		_segmentos.AbaSelecionada += aba => _conteudo.Content = _telas[aba];
		_conteudo.Content = _telas[0];

		// "Ver Titulos": abre a aba ja com os titulos da nota.
		notas.ViewModel.VerTitulosDaNota = numeroNota =>
		{
			_segmentos.Selecionar(AbaTitulos);
			return titulos.ViewModel.ConsultarPorNotaAsync(numeroNota);
		};

		// O conteudo fica fora da grade antiga antes de entrar na nova.
		(Content as Grid)?.Clear();
		var tela = new Grid { RowDefinitions = [new(44), new(GridLength.Star)] };
		tela.Add(_segmentos);
		tela.Add(_conteudo, 0, 1);
		Content = tela;
	}
}
