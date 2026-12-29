using PegadaMVM.Models;

namespace PegadaMVM.Services;

public enum DestinoLogin
{
	/// <summary>Usuario sincronizado neste aparelho: entra no app.</summary>
	Entrar,

	/// <summary>Usuario novo no aparelho, ou a base local e de outro usuario: vai direto para a Sincronizacao.</summary>
	Sincronizar,

	/// <summary>Passou de QTDDIASSINCRONIZACAO: avisa e vai para a Sincronizacao.</summary>
	SincronizarPorTempoLimite,
}

/// <summary>Autenticacao aceita pelo UsuarioService (local ou no servidor).</summary>
public record ResultadoAutenticacao(Usuario Usuario, DestinoLogin Destino);
