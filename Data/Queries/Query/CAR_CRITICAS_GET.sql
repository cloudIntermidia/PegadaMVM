SELECT SeqCritica, Critica, CodItemCarrinho, CodGradeItemCarrinho
FROM TBT_CRITICA_CARRINHO
WHERE CodCarrinho = @CodCarrinho
ORDER BY SeqCritica;
