SELECT COUNT(*) FROM TBT_ITEM_CARRINHO IC
INNER JOIN TBT_CARRINHO C ON C.CodCarrinho = IC.CodCarrinho
WHERE C.CodAtendimento = @CodAtendimento AND IC.CodProduto = @CodProduto AND C.CodSituacaoPedido IN ('1', '99');
