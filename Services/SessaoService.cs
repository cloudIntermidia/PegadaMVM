using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>
/// Guarda o usuario autenticado durante a sessao do app. Preenchido pelo LoginViewModel
/// apos autenticar, lido pelo cabecalho (e por qualquer outra tela que precise saber
/// quem esta logado). Limpo no Logoff.
/// </summary>
public class SessaoService
{
	private Usuario? _usuarioLogado;

	public Usuario? UsuarioLogado
	{
		get => _usuarioLogado;
		set
		{
			_usuarioLogado = value;
			UltimaInclusao = new UltimaInclusao();
		}
	}

	/// <summary>Tipo de pedido, semana e grade que o proximo produto aproveita. Recomeca a cada login.</summary>
	public UltimaInclusao UltimaInclusao { get; private set; } = new();

	private Atendimento? _atendimentoAtual;

	/// <summary>
	/// Atendimento em uso (equivalente a Session.ATENDIMENTO_ATUAL no app de referencia) -
	/// null quando nenhum esta aberto. Trocado via SelecaoAtendimento/NovoAtendimento
	/// (ver MainTabsViewModel), lido por qualquer tela que precise saber se ha atendimento
	/// ativo (ex: favoritar produto, calcular preco por cliente).
	///
	/// Toda atribuicao (inclusive pra null, ao fechar atendimento ou fazer logoff) dispara
	/// AtendimentoAlterado - equivalente ao MessagingCenter.Send("AtendimentoFoiAlterado") da
	/// referencia (CabecalhoViewModel/CatalogoPageViewModel.TrocarAtendimento), so que via
	/// evento de um singleton em vez de pub/sub global. CatalogoViewModel assina pra recarregar
	/// o catalogo com a tabela de preco do atendimento que acabou de ficar ativo.
	/// </summary>
	public Atendimento? AtendimentoAtual
	{
		get => _atendimentoAtual;
		set
		{
			_atendimentoAtual = value;
			AtendimentoAlterado?.Invoke();
		}
	}

	public event Action? AtendimentoAlterado;

	/// <summary>Um carrinho do atendimento foi criado, alterado ou removido: o numero no icone do Carrinho e recontado.</summary>
	public event Action? CarrinhosAlterados;

	public void AvisarCarrinhosAlterados() => CarrinhosAlterados?.Invoke();
}
