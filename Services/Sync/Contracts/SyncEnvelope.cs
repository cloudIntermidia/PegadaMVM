using System.Text.Json;

namespace PegadaMVM.Services.Sync.Contracts;

/// <summary>
/// O backend de sincronizacao (o mesmo usado pelo app Xamarin de referencia) responde a
/// maioria dos endpoints com um array JSON onde cada item preenche uma ou duas chaves, por
/// exemplo: [{"success":"true"}, {"data":"...json em texto..."}, {"tableinfo":"...json em texto..."}].
///
/// O app Xamarin original confia na posicao fixa desses itens (values[0], values[1], values[2]),
/// o que e fragil - se o servidor um dia mudar a ordem, tudo quebra silenciosamente. Este envelope
/// varre o array inteiro procurando por CHAVE em vez de posicao, e trata tanto o caso em que um
/// campo (ex: "data") vem como JSON aninhado quanto o caso em que vem como uma string contendo
/// JSON codificado (o backend faz as duas coisas dependendo do endpoint).
/// </summary>
public class SyncEnvelope
{
	private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

	private readonly Dictionary<string, JsonElement> _campos;

	private SyncEnvelope(Dictionary<string, JsonElement> campos)
	{
		_campos = campos;
	}

	public static SyncEnvelope Parse(string rawJson)
	{
		JsonDocument documento;
		try
		{
			documento = JsonDocument.Parse(rawJson);
		}
		catch (JsonException ex)
		{
			throw new SyncException("Resposta do servidor nao e um JSON valido.", ex);
		}

		var campos = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);

		using (documento)
		{
			if (documento.RootElement.ValueKind != JsonValueKind.Array)
				throw new SyncException("Resposta do servidor em formato inesperado (esperava um array JSON no nivel raiz).");

			foreach (var item in documento.RootElement.EnumerateArray())
			{
				if (item.ValueKind != JsonValueKind.Object)
					continue;

				foreach (var propriedade in item.EnumerateObject())
					campos[propriedade.Name] = propriedade.Value.Clone();
			}
		}

		return new SyncEnvelope(campos);
	}

	/// <summary>
	/// True somente quando o servidor respondeu explicitamente "success":"true". Qualquer outra
	/// coisa (false, ausente, formato inesperado) e tratado como falha - nunca como "acabaram os dados".
	/// Essa distincao e o que corrige o bug identificado no app Xamarin, onde success=false e
	/// falha de rede eram tratados exatamente como "tabela terminou", sem gerar nenhum erro.
	/// </summary>
	public bool IsSuccess => string.Equals(GetString("success"), "true", StringComparison.OrdinalIgnoreCase);

	public string? GetString(string chave)
	{
		if (!_campos.TryGetValue(chave, out var valor))
			return null;

		return valor.ValueKind switch
		{
			JsonValueKind.String => valor.GetString(),
			JsonValueKind.Null or JsonValueKind.Undefined => null,
			_ => valor.GetRawText(),
		};
	}

	public int? GetInt(string chave)
	{
		if (!_campos.TryGetValue(chave, out var valor))
			return null;

		if (valor.ValueKind == JsonValueKind.Number && valor.TryGetInt32(out var numero))
			return numero;

		return int.TryParse(GetString(chave), out var convertido) ? convertido : null;
	}

	/// <summary>
	/// Desserializa uma chave para um tipo concreto (ex: List&lt;SyncTableConfig&gt;,
	/// List&lt;TableColumnInfo&gt;), aceitando tanto JSON aninhado quanto string com JSON
	/// codificado dentro.
	/// </summary>
	public T? GetValue<T>(string chave)
	{
		if (!_campos.TryGetValue(chave, out var valor))
			return default;

		try
		{
			if (valor.ValueKind == JsonValueKind.String)
			{
				var texto = valor.GetString();
				return string.IsNullOrWhiteSpace(texto)
					? default
					: JsonSerializer.Deserialize<T>(texto, SerializerOptions);
			}

			return valor.Deserialize<T>(SerializerOptions);
		}
		catch (JsonException ex)
		{
			throw new SyncException($"Nao foi possivel interpretar o campo '{chave}' da resposta do servidor.", ex);
		}
	}

	/// <summary>
	/// Le uma chave especificamente como uma lista de linhas (array de objetos chave/valor),
	/// mantendo cada valor como texto bruto em vez de tentar adivinhar o tipo aqui - a
	/// conversao de tipo real acontece depois, usando o DataType de cada coluna.
	/// </summary>
	public List<Dictionary<string, string?>> GetRows(string chave)
	{
		if (!_campos.TryGetValue(chave, out var valor))
			return new List<Dictionary<string, string?>>();

		if (valor.ValueKind == JsonValueKind.String)
		{
			var texto = valor.GetString();
			if (string.IsNullOrWhiteSpace(texto))
				return new List<Dictionary<string, string?>>();

			try
			{
				using var documento = JsonDocument.Parse(texto);
				return ParseLinhas(documento.RootElement);
			}
			catch (JsonException ex)
			{
				throw new SyncException($"Nao foi possivel interpretar as linhas do campo '{chave}'.", ex);
			}
		}

		return ParseLinhas(valor);
	}

	private static List<Dictionary<string, string?>> ParseLinhas(JsonElement arrayElement)
	{
		var linhas = new List<Dictionary<string, string?>>();

		if (arrayElement.ValueKind != JsonValueKind.Array)
			return linhas;

		foreach (var linhaElement in arrayElement.EnumerateArray())
		{
			if (linhaElement.ValueKind != JsonValueKind.Object)
				continue;

			var linha = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
			foreach (var campo in linhaElement.EnumerateObject())
			{
				linha[campo.Name] = campo.Value.ValueKind switch
				{
					JsonValueKind.String => campo.Value.GetString(),
					JsonValueKind.Null or JsonValueKind.Undefined => null,
					_ => campo.Value.GetRawText(),
				};
			}

			linhas.Add(linha);
		}

		return linhas;
	}
}
