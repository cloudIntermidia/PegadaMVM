-- NOTAFISCAL_COMBO_SITUACAO_IOS do PegadaMV: todas as situacoes cadastradas.
SELECT S.CodSituacaoNotaFiscal AS Codigo, S.Descricao
  FROM TBT_SITUACAO_NOTA_FISCAL S
 WHERE S.Descricao IS NOT NULL
 ORDER BY S.Descricao;
