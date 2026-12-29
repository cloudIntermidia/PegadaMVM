-- Descontos registrados nos itens do carrinho; o item com ponto no codigo e do servidor.
SELECT D.CodCarrinho,
       CAST(D.SeqItemPedido AS INTEGER) AS CodItemCarrinho,
       D.CodDesconto,
       IFNULL(D.Acumulador, 0) AS Acumulador,
       CAST(REPLACE(IFNULL(D.PercentualDesconto, 0), ',', '.') AS REAL) AS Percentual
FROM TBT_ITEM_CARRINHO_DESC D
WHERE D.CodCarrinho = @CodCarrinho
  AND D.SeqItemPedido NOT LIKE '%.%'
  AND EXISTS (SELECT 1 FROM TBT_ITEM_CARRINHO I
              WHERE I.CodCarrinho = D.CodCarrinho AND CAST(I.CodItemCarrinho AS INTEGER) = CAST(D.SeqItemPedido AS INTEGER));
