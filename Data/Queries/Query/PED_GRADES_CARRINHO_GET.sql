-- PRO_GRADE_ITEM_PEDIDO_TELA do PegadaMV: tamanhos de todos os itens. Pais 1 = Brasil; nos outros, o tamanho de la e o
-- brasileiro em DescricaoOriginal.
SELECT G.CodItemCarrinho AS CodItemPedido,
       G.CodDerivacao,
       CAST(G.CodGradeItemCarrinho AS INTEGER) AS Sequencia,
       CAST(IFNULL(G.Qtd, 0) AS INTEGER) AS Qtd,
       IFNULL(DP.DescricaoDerivacao, D.Descricao) AS Descricao,
       CASE WHEN @CodPais <> '1' THEN D.Descricao END AS DescricaoOriginal
  FROM TBT_GRADE_ITEM_CARRINHO G
       INNER JOIN TBT_DERIVACAO D ON D.CodDerivacao = G.CodDerivacao
       LEFT JOIN TBT_DERIVACAO_PAIS DP ON DP.CodDerivacao = D.CodDerivacao AND DP.CodPais = @CodPais AND @CodPais <> '1'
 WHERE G.CodCarrinho = @Codigo
   AND (G.Excluido IS NULL OR G.Excluido = 0)
 ORDER BY CAST(G.CodItemCarrinho AS INTEGER), CAST(G.CodGradeItemCarrinho AS INTEGER);
