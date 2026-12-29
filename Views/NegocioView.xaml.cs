namespace PegadaMVM.Views;

public partial class NegocioView : ContentView
{
	private readonly PedidoView _pedidoView = new();
	private readonly TitulosView _titulosView = new();
	private readonly CadastroClienteView _cadastroClienteView = new();

	public NegocioView()
	{
		InitializeComponent();
		ConteudoSegmento.Content = _pedidoView;
	}

	private void OnPedidosClicked(object sender, EventArgs e) =>
		SelecionarSegmento(_pedidoView, BotaoPedidos);

	private void OnTitulosClicked(object sender, EventArgs e) =>
		SelecionarSegmento(_titulosView, BotaoTitulos);

	private void OnCadastroClientesClicked(object sender, EventArgs e) =>
		SelecionarSegmento(_cadastroClienteView, BotaoCadastroClientes);

	private void SelecionarSegmento(View conteudo, Button botaoSelecionado)
	{
		ConteudoSegmento.Content = conteudo;

		var estiloAtivo = (Style)Application.Current!.Resources["BotaoSegmentoAtivo"];
		var estiloInativo = (Style)Application.Current!.Resources["BotaoSegmentoInativo"];

		foreach (var botao in new[] { BotaoPedidos, BotaoTitulos, BotaoCadastroClientes })
			botao.Style = botao == botaoSelecionado ? estiloAtivo : estiloInativo;
	}
}
