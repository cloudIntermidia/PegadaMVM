using System.Diagnostics.CodeAnalysis;

namespace PegadaMVM.Services;

/// <summary>Guarda os ultimos itens usados; ao passar do limite descarta o que esta ha mais tempo sem uso.</summary>
public class CacheRecente<T>(int limite)
{
	private readonly Dictionary<string, LinkedListNode<(string Chave, T Valor)>> _nos = new();
	private readonly LinkedList<(string Chave, T Valor)> _ordem = new();
	private readonly object _trava = new();

	public bool TryObter(string chave, [MaybeNullWhen(false)] out T valor)
	{
		lock (_trava)
		{
			if (!_nos.TryGetValue(chave, out var no))
			{
				valor = default;
				return false;
			}

			_ordem.Remove(no);
			_ordem.AddFirst(no);
			valor = no.Value.Valor;
			return true;
		}
	}

	public void Guardar(string chave, T valor)
	{
		lock (_trava)
		{
			if (_nos.Remove(chave, out var antigo))
				_ordem.Remove(antigo);

			_nos[chave] = _ordem.AddFirst((chave, valor));

			if (_nos.Count > limite)
			{
				_nos.Remove(_ordem.Last!.Value.Chave);
				_ordem.RemoveLast();
			}
		}
	}
}
