-- Preco da tabela de hoje e nao o do carrinho copiado (PRO_ITEM_PEDIDO_COPIA_GET).
SELECT CAST(I.CodItemCarrinho AS INTEGER) AS CodItemCarrinho, I.CodProduto,
       COALESCE(NULLIF(I.CodGrade, ''), '999') AS CodGrade,
       CAST(IFNULL(I.QtdCaixa, 1) AS INTEGER) AS QtdCaixa,
       ROUND(IFNULL(ITP.Preco, I.ValorUnitario), 2) AS Preco
FROM TBT_ITEM_CARRINHO I
LEFT JOIN TBT_ITEM_TABELA_PRECO ITP ON ITP.CodProduto = I.CodProduto AND ITP.CodTabelaPreco = @CodTabelaPreco
WHERE I.CodCarrinho = @CodCarrinho
GROUP BY I.CodItemCarrinho
ORDER BY I.CodItemCarrinho;
