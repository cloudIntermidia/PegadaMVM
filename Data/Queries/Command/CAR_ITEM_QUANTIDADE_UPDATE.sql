UPDATE TBT_ITEM_CARRINHO
SET QtdTotal = @QtdTotal, QtdCaixa = IFNULL(@QtdCaixa, QtdCaixa), ItemSemGrade = 0
WHERE CodCarrinho = @CodCarrinho AND CodItemCarrinho = @CodItemCarrinho;
