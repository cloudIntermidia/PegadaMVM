-- Pares da mesma caixa avulsa ja vendidos em outros itens de carrinho ainda aberto.
SELECT G.CodDerivacao, CAST(SUM(G.Qtd * IFNULL(NULLIF(IC.QtdCaixa, 0), 1)) AS INTEGER) AS Qtd
FROM TBT_ITEM_CARRINHO IC
INNER JOIN TBT_CARRINHO C ON C.CodCarrinho = IC.CodCarrinho AND C.CodTipoPedido = '7' AND C.CodSituacaoPedido IN ('1', '3', '99')
INNER JOIN TBT_GRADE_ITEM_CARRINHO G ON G.CodCarrinho = IC.CodCarrinho AND G.CodItemCarrinho = IC.CodItemCarrinho
WHERE IC.CodItemProntaEntrega = (SELECT I.CodItemProntaEntrega FROM TBT_ITEM_CARRINHO I
                                 WHERE I.CodCarrinho = @CodCarrinho AND I.CodItemCarrinho = @CodItemCarrinho)
  AND NOT (IC.CodCarrinho = @CodCarrinho AND IC.CodItemCarrinho = @CodItemCarrinho)
GROUP BY G.CodDerivacao;
