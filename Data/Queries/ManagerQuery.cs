using System.Reflection;
using System.Text.RegularExpressions;

namespace PegadaMVM.Data.Queries;

/// <summary>
/// Carrega SQL de arquivos embutidos (Data/Queries/{pasta}/{nomeArquivo}.sql) e resolve os
/// parametros nomeados (@Nome) do texto para o formato posicional (?) que o sqlite-net-pcl
/// espera, devolvendo o array de valores na MESMA ordem em que os "?" aparecem no SQL final.
/// Implementacao propria deste projeto - sem vinculo com o ManagerQuery do Pegada.Core/
/// MobiliVendas.Core (app Xamarin de referencia).
///
/// O valor do parametro nunca e concatenado como texto no SQL (evita SQL injection) - so o
/// NOME do parametro e substituido por "?"; o dado em si sempre vai pelo array posicional que o
/// proprio sqlite-net liga com bind seguro.
///
/// "fragmentos" resolve trechos ESTRUTURAIS opcionais (AND dinamico, lista de niveis, IN (...)
/// de tamanho variavel) por substituicao de texto ({Nome}) ANTES da resolucao de parametros -
/// usado só quando o proprio formato do SQL muda (com ou sem uma clausula), nunca pra carregar
/// valor de dado do usuario.
/// </summary>
public static class ManagerQuery
{
	private static readonly Regex ParametroRegex = new(@"@([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.Compiled);

	public static (string Sql, object[] Parametros) MakeSql(
		string nomeArquivo,
		string pasta,
		object? parametros = null,
		IReadOnlyDictionary<string, string>? fragmentos = null)
	{
		string texto = CarregarTexto(nomeArquivo, pasta);
		texto = SubstituirFragmentos(texto, fragmentos);
		return ResolverParametros(texto, parametros);
	}

	private static string CarregarTexto(string nomeArquivo, string pasta)
	{
		string recurso = $"PegadaMVM.Data.Queries.{pasta}.{nomeArquivo}.sql";
		var assembly = typeof(ManagerQuery).Assembly;
		using var stream = assembly.GetManifestResourceStream(recurso)
			?? throw new InvalidOperationException(
				$"Arquivo de query nao encontrado: {recurso}. Confirme que existe em Data/Queries/{pasta}/{nomeArquivo}.sql e esta marcado como EmbeddedResource no csproj.");

		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	private static string SubstituirFragmentos(string texto, IReadOnlyDictionary<string, string>? fragmentos)
	{
		if (fragmentos is null)
			return texto;

		foreach (var (nome, valor) in fragmentos)
			texto = texto.Replace("{" + nome + "}", valor);

		return texto;
	}

	private static (string Sql, object[] Parametros) ResolverParametros(string texto, object? parametros)
	{
		var valoresPorNome = ObterValoresPorNome(parametros);
		var valoresOrdenados = new List<object>();

		string sql = ParametroRegex.Replace(texto, match =>
		{
			string nome = match.Groups[1].Value;
			if (!valoresPorNome.TryGetValue(nome, out var valor))
				throw new InvalidOperationException($"Parametro '@{nome}' nao foi informado para esta query.");

			valoresOrdenados.Add(valor!);
			return "?";
		});

		return (sql, valoresOrdenados.ToArray());
	}

	private static IReadOnlyDictionary<string, object?> ObterValoresPorNome(object? parametros)
	{
		if (parametros is null)
			return new Dictionary<string, object?>();

		if (parametros is IReadOnlyDictionary<string, object?> dicionario)
			return dicionario;

		return parametros.GetType()
			.GetProperties(BindingFlags.Public | BindingFlags.Instance)
			.ToDictionary(p => p.Name, p => p.GetValue(parametros));
	}
}
