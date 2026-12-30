SELECT CodSituacaoPedido AS Situacao, CAST(IFNULL(QtdTotal, 0) AS INTEGER) AS QtdTotal,
       (SELECT CAST(IFNULL(SUM(I.QtdTotal), 0) AS INTEGER) FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = C.CodCarrinho) AS QtdItens
  FROM TBT_CARRINHO C WHERE C.CodCarrinho = @CodCarrinho;
