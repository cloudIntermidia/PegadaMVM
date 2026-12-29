SELECT IFNULL(MAX(CodGradeItemCarrinho), 0) + 1 FROM TBT_GRADE_ITEM_CARRINHO
WHERE CodCarrinho = @CodCarrinho AND CodItemCarrinho = @CodItemCarrinho;
