-- Todas as situacoes, sem o codigo na descricao (COMBO_SITUACAO_TITULO do Pegada.Core).
SELECT CAST(CodSituacaoTitulo AS TEXT) AS Codigo, Descricao
  FROM TBT_SITUACAO_TITULO
 GROUP BY CodSituacaoTitulo
 ORDER BY CodSituacaoTitulo
