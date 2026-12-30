-- PRO_ITEM_PEDIDO_GET do PegadaMV com o PVL e os cinco descontos: itens do pedido do ERP na impressao e na planilha.
SELECT CAST(I.CodItemPedido AS INTEGER) AS CodItemCarrinho,
       I.CodProduto,
       P.CodProdutoFoto,
       P.CodModelo,
       CASE WHEN I.CodKit IS NOT NULL THEN RTRIM(I.CodKit) || ' - ' ELSE '' END || P.CodProduto || ' - ' || P.Descricao AS Descricao,
       P.DescricaoCompleta,
       CAST(IFNULL(I.QtdCaixa, 0) AS INTEGER) AS QtdCaixa,
       CAST(IFNULL(I.QtdTotal, 0) AS INTEGER) AS QtdTotal,
       CAST(IFNULL(I.QtdCaixa * I.QtdTotal, 0) AS INTEGER) AS QtdTotalNaCaixa,
       (SELECT ITP.PrecoPVL FROM TBT_ITEM_TABELA_PRECO ITP WHERE ITP.CodTabelaPreco = @CodTabelaPreco AND ITP.CodProduto = I.CodProduto LIMIT 1) AS PrecoPVL,
       I.ValorUnitario,
       IFNULL(I.ValorUnitarioLiquido, I.ValorUnitario) AS ValorUnitarioLiquido,
       I.ValorUnitario * (I.QtdTotal * I.QtdCaixa) AS ValorTotal,
       IFNULL(I.ValorUnitarioLiquido, I.ValorUnitario) * (I.QtdTotal * I.QtdCaixa) AS ValorTotalLiquido,
       I.PerDs1 AS PercDesc, I.PerDs1 AS PercDesc1, I.PerDs2 AS PercDesc2, I.PerDs3 AS PercDesc3, I.PerDs4 AS PercDesc4, I.PerDs5 AS PercDesc5,
       I.DistribuicaoGrade
  FROM TBT_ITEM_PEDIDO I
       LEFT JOIN TBT_PRODUTO P ON P.CodProduto = I.CodProduto
 WHERE I.CodPedido = @CodPedido
   AND (I.Excluido IS NULL OR I.Excluido = 0)
 GROUP BY I.CodItemPedido
 ORDER BY CAST(I.CodItemPedido AS INTEGER);
