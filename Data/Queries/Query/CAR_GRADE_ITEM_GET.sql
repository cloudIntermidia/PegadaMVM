-- PRO_GRADE_ITEM_CARRINHO_GET do PegadaMV. Cliente de fora do Brasil: Descricao e o tamanho no pais dele e
-- DescricaoOriginal o brasileiro; sem nenhum tamanho traduzido para o pais, vale so o brasileiro.
SELECT G.CodDerivacao,
       CAST(IFNULL(G.Qtd, 0) AS INTEGER) AS Qtd,
       COALESCE(CASE WHEN @CodPais <> '1' THEN DP.DescricaoDerivacao END, D.Descricao) AS Descricao,
       CASE WHEN @CodPais <> '1' AND EXISTS (SELECT 1 FROM TBT_DERIVACAO_PAIS X WHERE X.CodPais = @CodPais) THEN D.Descricao END AS DescricaoOriginal
FROM TBT_GRADE_ITEM_CARRINHO G
LEFT JOIN TBT_DERIVACAO D ON D.CodDerivacao = G.CodDerivacao
LEFT JOIN TBT_DERIVACAO_PAIS DP ON DP.CodDerivacao = G.CodDerivacao AND DP.CodPais = @CodPais
WHERE G.CodCarrinho = @CodCarrinho AND G.CodItemCarrinho = @CodItemCarrinho
GROUP BY G.CodGradeItemCarrinho
ORDER BY G.CodGradeItemCarrinho;
