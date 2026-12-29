UPDATE TBT_GRADE_ITEM_CARRINHO SET Qtd = @Qtd
WHERE CodCarrinho = @CodCarrinho AND CodItemCarrinho = @CodItemCarrinho AND CodDerivacao = @CodDerivacao;
