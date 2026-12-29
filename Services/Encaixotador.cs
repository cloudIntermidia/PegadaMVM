namespace PegadaMVM.Services;

/// <summary>Caixas iguais de um corrugado, com os pares de cada tamanho (na ordem da grade).</summary>
public record CaixaCalculada(int Corrugado, int[] Pares)
{
	public int Quantidade { get; set; } = 1;

	public bool MesmaGrade(CaixaCalculada outra) => Corrugado == outra.Corrugado && Pares.SequenceEqual(outra.Pares);
}

/// <summary>Distribui a grade digitada em caixas (Encaixotamento.m do PegadaIOS).</summary>
public static class Encaixotador
{
	/// <summary>Comeca pelo corrugado escolhido; o que nao fecha cai para os menores.</summary>
	public static List<CaixaCalculada> Distribuir(IEnumerable<int> pares, int corrugado, IEnumerable<int> corrugadosPossiveis)
	{
		var saldo = pares.ToArray();
		var corrugados = corrugadosPossiveis.Where(c => c > 0).OrderByDescending(c => c).ToList();
		if (corrugados.Count == 0)
			corrugados.Add(corrugado);

		var caixas = new List<CaixaCalculada>();
		while (saldo.Sum() > 0)
		{
			if (saldo.Sum() >= corrugado)
			{
				Juntar(caixas, MontarCaixa(saldo, corrugado));
				continue;
			}

			if (corrugados.Count > 1)
			{
				corrugados.RemoveAt(0);
				corrugado = corrugados[0];
				continue;
			}

			// Ultimo corrugado: a sobra vai inteira numa caixa so.
			Juntar(caixas, new CaixaCalculada(corrugados[0], [.. saldo]));
			break;
		}

		return caixas;
	}

	/// <summary>Enche uma caixa na proporcao dos pares que faltam, tirando-os do saldo.</summary>
	private static CaixaCalculada MontarCaixa(int[] saldo, int corrugado)
	{
		var caixa = new int[saldo.Length];
		var fator = (double)saldo.Sum() / corrugado;
		var livres = corrugado;

		while (livres > 0)
		{
			var antes = livres;
			for (var i = 0; i < saldo.Length; i++)
				Colocar(i, saldo[i] == 1 ? 1 : Arredondar(saldo[i] / fator));

			// Nenhum par coube pela proporcao: um de cada tamanho, para nao repetir para sempre.
			if (livres == antes)
				for (var i = 0; i < saldo.Length; i++)
					Colocar(i, 1);
		}

		return new CaixaCalculada(corrugado, caixa);

		void Colocar(int tamanho, int quantidade)
		{
			quantidade = Math.Min(quantidade, Math.Min(saldo[tamanho], livres));
			caixa[tamanho] += quantidade;
			saldo[tamanho] -= quantidade;
			livres -= quantidade;
		}
	}

	private static int Arredondar(double valor) =>
		(int)Math.Round(Math.Round(valor, 2, MidpointRounding.AwayFromZero), MidpointRounding.AwayFromZero);

	private static void Juntar(List<CaixaCalculada> caixas, CaixaCalculada nova)
	{
		if (caixas.FirstOrDefault(c => c.MesmaGrade(nova)) is { } igual)
			igual.Quantidade += nova.Quantidade;
		else
			caixas.Add(nova);
	}
}
