namespace PegadaMVM.ViewModels;

/// <summary>Destinos da barra inferior e do menu Mais.</summary>
public static class Abas
{
	public const string Catalogo = "Catalogo";
	public const string ProntaEntrega = "ProntaEntrega";
	public const string Carrinho = "Carrinho";
	public const string Negocio = "Negocio";
	public const string PedidoFacil = "PedidoFacil";
	public const string Mais = "Mais";

	public const string Comunicacao = "Comunicacao";
	public const string Representante = "Representante";
	public const string AcervoDigital = "AcervoDigital";
	public const string Universidade = "Universidade";

	/// <summary>Paginas da internet, sem o cabecalho do app. Enderecos fixos, como no PegadaMV; o Pedido Facil so responde em https.</summary>
	public static readonly IReadOnlyDictionary<string, string> Sites = new Dictionary<string, string>
	{
		[PedidoFacil] = "https://externo2.pegada.com.br:3001",
		[Representante] = "https://calcadospegada.my.site.com/Representantes/s/",
		[AcervoDigital] = "https://acervodigital.pegada.com.br/login",
		[Universidade] = "https://university.pegada.com.br/users/login",
	};
}
