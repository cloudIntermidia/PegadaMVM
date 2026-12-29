SELECT CAST(CodItemCarrinho AS INTEGER) AS CodItemCarrinho, CAST(CodGradeItemCarrinho AS INTEGER) AS CodGradeItemCarrinho, CodDerivacao,
       CAST(IFNULL(Qtd, 0) AS INTEGER) AS Qtd, CAST(CodInstalacao AS TEXT) AS CodInstalacao
FROM TBT_GRADE_ITEM_CARRINHO WHERE CodCarrinho = @CodCarrinho ORDER BY CodItemCarrinho, CodGradeItemCarrinho;
