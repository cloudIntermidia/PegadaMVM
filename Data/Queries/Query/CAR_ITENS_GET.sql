-- PRO_ITEM_CARRINHO_GET do PegadaMV. PercDesc vem como texto com virgula em bases antigas.
SELECT I.CodCarrinho,
       CAST(I.CodItemCarrinho AS INTEGER) AS CodItemCarrinho,
       I.CodProduto,
       P.CodProdutoFoto,
       P.CodModelo,
       CASE WHEN I.CodKit IS NOT NULL THEN RTRIM(I.CodKit) || ' - ' || P.CodProduto || ' - ' || P.Descricao ELSE P.CodProduto || ' - ' || P.Descricao END AS Descricao,
       P.DescricaoCompleta,
       NA.Descricao AS Categoria,
       I.CodDeposito,
       RTRIM(I.CodKit) AS CodKit,
       I.CodGrade,
       IFNULL(I.QtdCaixa, 1) AS QtdCaixa,
       IFNULL(I.QtdTotal, 0) AS QtdTotal,
       IFNULL(I.QtdCaixa * I.QtdTotal, 0) AS QtdTotalNaCaixa,
       ITP.PrecoPVL,
       I.ValorUnitario,
       ROUND(I.ValorUnitarioLiquido, 2) AS ValorUnitarioLiquido,
       IFNULL(I.ValorUnitario * (IFNULL(I.QtdCaixa, 1) * I.QtdTotal), 0) AS ValorTotal,
       IFNULL(I.ValorUnitarioLiquido * (IFNULL(I.QtdCaixa, 1) * I.QtdTotal), 0) AS ValorTotalLiquido,
       TP.Moeda,
       CAST(REPLACE(IFNULL(I.PercDesc, 0), ',', '.') AS REAL) AS PercDesc,
       CAST(REPLACE(IFNULL(I.PercDesc1, 0), ',', '.') AS REAL) AS PercDesc1,
       CAST(REPLACE(IFNULL(I.PercDesc2, 0), ',', '.') AS REAL) AS PercDesc2,
       CAST(REPLACE(IFNULL(I.PercDesc3, 0), ',', '.') AS REAL) AS PercDesc3,
       CAST(REPLACE(IFNULL(I.PercDesc4, 0), ',', '.') AS REAL) AS PercDesc4,
       CAST(REPLACE(IFNULL(I.PercDesc5, 0), ',', '.') AS REAL) AS PercDesc5,
       I.NomeLoja,
       I.Markup,
       -- Markup do cliente so quando o carrinho aplica markup.
       CASE WHEN C.IsAplicaMarkup = 1 THEN IFNULL(C.Markup, 0) END AS MarkupCliente,
       IFNULL(I.ItemSemGrade, 0) AS ItemSemGrade,
       -- O estoque avulso e gravado como DISPONIVEL; a caixa de origem diz que e avulso.
       CASE WHEN EXISTS (SELECT 1 FROM TBT_ITEM_PRONTA_ENTREGA IPEA
                         WHERE IPEA.CodItemProntaEntrega = I.CodItemProntaEntrega AND IFNULL(IPEA.IndEstoqueAvulso, 0) > 0) THEN 'AVULSO'
            WHEN I.DataDisponibilidade IS NULL OR I.DataDisponibilidade = 'DISPONIVEL' THEN I.DataDisponibilidade
            ELSE strftime('%d/%m/%Y', I.DataDisponibilidade) END AS DataDisponivel
FROM TBT_ITEM_CARRINHO I
LEFT JOIN TBT_CARRINHO C ON C.CodCarrinho = I.CodCarrinho
LEFT JOIN TBT_ITEM_TABELA_PRECO ITP ON ITP.CodTabelaPreco = I.CodTabelaPreco AND ITP.CodProduto = I.CodProduto
LEFT JOIN TBT_PRODUTO P ON P.CodProduto = I.CodProduto
LEFT JOIN TBT_TABELA_PRECO TP ON TP.CodTabelaPreco = I.CodTabelaPreco
LEFT JOIN TBT_NIVEL_PRODUTO NP ON NP.CodProduto = I.CodProduto AND NP.CodNivel = '3'
LEFT JOIN TBT_NIVEL_ATRIBUTO NA ON NA.CodNivel = NP.CodNivel AND NA.CodAtributo = NP.CodAtributo
WHERE I.CodCarrinho = @CodCarrinho
GROUP BY I.CodItemCarrinho
ORDER BY I.CodItemCarrinho;
