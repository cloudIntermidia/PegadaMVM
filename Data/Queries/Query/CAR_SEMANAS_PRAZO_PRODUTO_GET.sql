-- PRO_SEMANA_FABRICA_PRODUTO_GET do PegadaMV.
SELECT DISTINCT
  CodSemana,
  DataInicial,
  DataFinal,
  CodFabrica
  FROM TBT_FABRICA_SEMANAS
 WHERE CodFabrica IN ({Fabricas})
 AND QuantidadeDisponivel > 0
 AND DataInicial > @DataMinima
 AND DataFinal > Date('now')
 AND EXISTS (
     SELECT * FROM TBT_ITEM_TABELA_PRECO ITP
     WHERE DataInicial >= ITP.DataEntregaInicial
     AND DataFinal <= ITP.DataEntregaFinal
     AND ITP.CodProduto = @CodProduto
     AND ITP.CodTabelaPreco = @CodTabelaPreco
 )
 ORDER BY DataInicial ASC;
