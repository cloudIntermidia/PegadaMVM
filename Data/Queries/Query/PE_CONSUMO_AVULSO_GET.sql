-- Pares por caixa e tamanho que ja estao em carrinho de pronta entrega (BuscarConsumoEstoqueAvulso do PegadaMV).
SELECT IC.CodItemProntaEntrega, G.CodDerivacao, SUM(G.Qtd * IFNULL(NULLIF(IC.QtdCaixa, 0), 1)) AS Qtd
FROM TBT_ITEM_CARRINHO IC
INNER JOIN TBT_CARRINHO C ON C.CodCarrinho = IC.CodCarrinho
INNER JOIN TBT_GRADE_ITEM_CARRINHO G ON G.CodCarrinho = IC.CodCarrinho AND G.CodItemCarrinho = IC.CodItemCarrinho
WHERE IC.CodProduto = @CodProduto AND IC.CodItemProntaEntrega > ''
  AND C.CodTipoPedido = '7' AND C.CodSituacaoPedido IN ('1', '3', '99')
GROUP BY IC.CodItemProntaEntrega, G.CodDerivacao;
