SELECT IFNULL(MAX(CodItemCarrinho), 0) + 1 FROM TBT_ITEM_CARRINHO WHERE CodCarrinho = @CodCarrinho;
