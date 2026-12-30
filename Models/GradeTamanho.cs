using CommunityToolkit.Mvvm.ComponentModel;

namespace PegadaMVM.Models;

/// <summary>Um tamanho da grade do Detalhe do Produto ou de uma caixa do encaixotamento.</summary>
public partial class GradeTamanho : ObservableObject
{
	private const int MaximoDigitos = 3;

	public string CodDerivacao { get; set; } = string.Empty;

	public string CodGrade { get; set; } = string.Empty;

	/// <summary>Posicao do tamanho no item do pedido.</summary>
	public string? Sequencia { get; set; }

	/// <summary>Tamanho no pais do cliente.</summary>
	public string? Descricao { get; set; }

	/// <summary>Tamanho brasileiro, so para cliente de outro pais.</summary>
	public string? DescricaoOriginal { get; set; }

	/// <summary>Valor do toque longo e do Limpar: 0 nos tamanhos, 1 na quantidade de caixas.</summary>
	public int Minimo { get; init; }

	/// <summary>Na Pronta Entrega, o que ha em estoque; nulo nao limita.</summary>
	public int? Maximo { get; init; }

	[ObservableProperty]
	private int qtd;

	[ObservableProperty]
	private bool selecionado;

	public GradeTamanho Copiar(int quantidade) => new()
	{
		CodDerivacao = CodDerivacao,
		CodGrade = CodGrade,
		Descricao = Descricao,
		DescricaoOriginal = DescricaoOriginal,
		Qtd = quantidade,
	};

	/// <summary>Tecla do teclado numerico: o primeiro digito depois de selecionar substitui o valor.</summary>
	public static int Digitar(int valor, string digito, bool substituir)
	{
		var texto = substituir || valor == 0 ? string.Empty : valor.ToString();
		return texto.Length < MaximoDigitos ? int.Parse(texto + digito) : valor;
	}
}
