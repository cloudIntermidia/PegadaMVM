DELETE FROM TBT_ITEM_CARRINHO_DESC
WHERE CodCarrinho = @CodCarrinho AND SeqItemPedido NOT LIKE '%.%' AND CAST(SeqItemPedido AS INTEGER) = @CodItemCarrinho;
