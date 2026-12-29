-- Todos os tamanhos da grade do item, com o que ja foi pedido. Letras antes, numeros em ordem.
SELECT DG.CodDerivacao, D.Descricao, CAST(IFNULL(GIC.Qtd, 0) AS INTEGER) AS Qtd, DG.CodGrade
FROM TBT_ITEM_CARRINHO I
INNER JOIN TBT_DERIVACAO_GRADE DG ON DG.CodGrade = I.CodGrade
INNER JOIN TBT_DERIVACAO D ON D.CodDerivacao = DG.CodDerivacao
LEFT JOIN TBT_GRADE_ITEM_CARRINHO GIC ON GIC.CodCarrinho = I.CodCarrinho AND GIC.CodItemCarrinho = I.CodItemCarrinho AND GIC.CodDerivacao = DG.CodDerivacao
WHERE I.CodCarrinho = @CodCarrinho AND I.CodItemCarrinho = @CodItemCarrinho
  AND (DG.IndAtivo = 1 OR GIC.CodGradeItemCarrinho IS NOT NULL)
GROUP BY DG.CodDerivacao
ORDER BY CASE WHEN D.Descricao GLOB '[0-9]*' THEN 1 ELSE 0 END, CAST(D.Descricao AS REAL), D.Descricao, DG.Ordem;
