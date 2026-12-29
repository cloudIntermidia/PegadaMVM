namespace PegadaMVM.Services.Sync.Contracts;

/// <summary>
/// Resposta do endpoint GetBlocosIDsFotos: dado um bloco de IDs que o device ja tem
/// localmente, o servidor devolve quantos (RowCount) e quais (Ids, string separada por
/// virgula) IDs existem no servidor mas NAO estao nesse bloco local - ou seja, o que falta
/// baixar. Base do protocolo de diff por bloco de ID usado para fotos (ver FotoSyncEngine).
/// </summary>
public class BlocoIdsResult
{
	public int RowCount { get; set; }
	public string Ids { get; set; } = string.Empty;
}
