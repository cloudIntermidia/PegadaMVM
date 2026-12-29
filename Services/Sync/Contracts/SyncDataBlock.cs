namespace PegadaMVM.Services.Sync.Contracts;

/// <summary>
/// Um bloco de linhas baixado do servidor (resposta do GetData), ja com as colunas
/// descritas junto. Linhas ficam como texto bruto (nao convertidas ainda) - a conversao
/// para o tipo real (int, data, decimal...) acontece na hora de gravar no SQLite,
/// usando o DataType de cada coluna.
/// </summary>
public record SyncDataBlock(List<Dictionary<string, string?>> Linhas, List<TableColumnInfo> Colunas);
