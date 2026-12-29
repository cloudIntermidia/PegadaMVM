using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>Codigo a pesquisar e o estoque do icone tocado; sem ele, pesquisa em todos.</summary>
public record PedidoProntaEntrega(string Codigo, TipoEstoquePE? Estoque);

/// <summary>
/// Mediador entre telas que vivem dentro da area central da MainTabsPage (cabecalho e tab bar
/// fixos, so o meio troca - ver MainTabsPage.xaml/MainTabsViewModel.ConteudoAtual). Sem Shell
/// nem NavigationPage aqui, entao uma tela que nao e uma das abas (ex: Combinacoes, aberta a
/// partir de um card do Catalogo) precisa de um jeito de pedir pra MainTabsViewModel trocar o
/// conteudo sem conhece-la diretamente - dai esse singleton com eventos, registrado em
/// MauiProgram.cs. MainTabsViewModel e quem guarda o historico (pilha de verdade - ver
/// _historicoConteudo la), entao Catalogo -> Combinacoes -> Detalhe -> Voltar -> Voltar volta
/// um nivel de cada vez, nao so pro ultimo destino.
/// </summary>
public class ConteudoNavegacaoService
{
	public event Action<View>? NavegarSolicitado;

	public event Action? VoltarSolicitado;

	/// <summary>Icones de estoque do Catalogo: abre a aba Pronta Entrega ja consultando o produto.</summary>
	public event Action<PedidoProntaEntrega>? ProntaEntregaSolicitada;

	public event Action<string>? AbaSolicitada;

	public void AbrirAba(string aba) => AbaSolicitada?.Invoke(aba);

	public void AbrirProntaEntrega(PedidoProntaEntrega pedido) => ProntaEntregaSolicitada?.Invoke(pedido);

	public void NavegarPara(View destino) => NavegarSolicitado?.Invoke(destino);

	public void Voltar() => VoltarSolicitado?.Invoke();
}
