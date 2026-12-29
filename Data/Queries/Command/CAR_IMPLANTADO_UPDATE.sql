UPDATE TBT_CARRINHO SET CodPedido = NULLIF(@CodPedido, ''), CodSituacaoPedido = @CodSituacaoPedido WHERE CodCarrinho = @CodCarrinho;
