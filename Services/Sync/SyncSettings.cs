namespace PegadaMVM.Services.Sync;

/// <summary>
/// Configuracao do motor de sincronizacao. Este e um projeto-modelo generico, entao
/// BaseUrl comeca vazia de proposito - preencha com a URL real do servidor (o mesmo
/// backend ja usado pelo app Xamarin) quando houver um ambiente de teste disponivel.
/// Sem BaseUrl configurada, a sincronizacao falha de forma clara e explicita, em vez de
/// travar ou dar um erro confuso.
/// </summary>
public class SyncSettings
{
	/// <summary>
	/// Endereco base do servidor de sincronizacao (ex: "https://servidor.cliente.com.br/api").
	/// Vazio neste modelo generico - configurar por cliente quando este projeto for replicado,
	/// idealmente vindo de configuracao (appsettings/build config) em vez de hardcoded.
	/// </summary>
	public string BaseUrl { get; set; } = string.Empty;

	/// <summary>Enviado como "devicetype" em toda chamada - "tablet" no app de referencia.</summary>
	public string DeviceType { get; set; } = "tablet";

	/// <summary>Tentativas por chamada HTTP antes de desistir e propagar o erro.</summary>
	public int MaxTentativas { get; set; } = 3;

	/// <summary>Espera antes da 1a nova tentativa; dobra a cada tentativa seguinte (backoff exponencial).</summary>
	public TimeSpan EsperaEntreTentativas { get; set; } = TimeSpan.FromSeconds(2);

	/// <summary>
	/// Timeout de cada chamada HTTP individual. 30s bastava para as tabelas normais (paginadas
	/// em blocos pequenos), mas GetBlocosIDsFotos comparando um bloco de milhares de IDs contra
	/// uma tabela de dezenas de milhares de fotos (confirmado contra o servidor real: perto de
	/// 60s so essa comparacao) e GetDataByIDs baixando 50 fotos em base64 de uma vez precisam de
	/// mais margem - timeout curto aqui vira falha (com retry) por lentidao, nao por erro de
	/// verdade.
	/// </summary>
	public TimeSpan TimeoutPorChamada { get; set; } = TimeSpan.FromSeconds(120);

	/// <summary>
	/// Quantas tabelas (alem da primeira, que sempre sincroniza sozinha) podem baixar em
	/// paralelo. O app Xamarin original sincroniza uma tabela de cada vez; aqui isso e
	/// paralelizado com um limite, ja que a maioria das tabelas nao depende umas das outras.
	/// </summary>
	public int ConcorrenciaMaxima { get; set; } = 3;

	public bool TemBaseUrlConfigurada => !string.IsNullOrWhiteSpace(BaseUrl);
}
