-- PRO_SEMANA_FABRICA_SEM_PRODUTO_GET do PegadaMV.
SELECT DISTINCT
  CodSemana,
  DataInicial,
  DataFinal,
  CodFabrica
  FROM TBT_FABRICA_SEMANAS
 WHERE CodFabrica in ({Fabricas})
 AND QuantidadeDisponivel > 0
 AND DataInicial >= (
     SELECT MAX(ITP.DataEntregaInicial )
       FROM TBT_ITEM_TABELA_PRECO ITP
      WHERE ITP.CodTabelaPreco = @CodTabelaPreco
      AND ITP.CodProduto IN (
                SELECT CodProduto
                  FROM TBT_ITEM_CARRINHO
                 WHERE CodCarrinho = @CodCarrinho
            )
 )
 AND DataFinal <= (
          SELECT MIN(ITP.DataEntregaFinal )
            FROM TBT_ITEM_TABELA_PRECO ITP
           WHERE ITP.CodTabelaPreco = @CodTabelaPreco
           AND ITP.CodProduto IN (
                     SELECT CodProduto
                       FROM TBT_ITEM_CARRINHO
                      WHERE CodCarrinho = @CodCarrinho
                 )
      )
 ORDER BY DataInicial ASC;
