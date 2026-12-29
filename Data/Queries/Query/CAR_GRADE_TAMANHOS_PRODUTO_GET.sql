-- PRO_TAMANHOS_POSSIVEIS_PRODUTO_GET do PegadaMV: a grade e a do modelo. Para cliente de fora do Brasil
-- (pais diferente de 1), Descricao e o tamanho no pais dele e DescricaoOriginal o brasileiro.
SELECT D.CodDerivacao,
       0 AS Qtd,
       CASE WHEN @CodPais = '1' THEN D.Descricao ELSE DP.DescricaoDerivacao END AS Descricao,
       CASE WHEN @CodPais = '1' THEN NULL ELSE D.Descricao END AS DescricaoOriginal,
       G.CodGrade
FROM TBT_GRADE G
JOIN TBT_DERIVACAO_GRADE DG ON DG.CodGrade = G.CodGrade AND DG.IndAtivo = 1
JOIN TBT_DERIVACAO D ON D.CodDerivacao = DG.CodDerivacao
JOIN TBT_MODELO M ON M.CodGrade = G.CodGrade
JOIN TBT_PRODUTO P ON P.CodModelo = M.CodModelo AND P.CodProduto = @CodProduto
LEFT JOIN TBT_DERIVACAO_PAIS DP ON DP.CodDerivacao = D.CodDerivacao AND DP.CodPais = @CodPais
GROUP BY D.CodDerivacao
ORDER BY CAST(D.Descricao AS DECIMAL);
