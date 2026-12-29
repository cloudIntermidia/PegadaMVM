SELECT P.CodProduto || ' - ' || P.Descricao AS Descricao,
       I.ValorUnitario, I.ValorUnitarioLiquido, I.ValorUnitarioLiquidoOriginal, I.ValorUnitarioLiquidoDif, I.Markup, ITP.PrecoPVL,
       CAST(REPLACE(IFNULL(I.PercDesc1, 0), ',', '.') AS REAL) AS PercDesc1,
       CAST(REPLACE(IFNULL(CLI.PercentualAjustePrecoItem, 0), ',', '.') AS REAL) AS PercentualAjuste
FROM TBT_ITEM_CARRINHO I
LEFT JOIN TBT_CARRINHO C ON C.CodCarrinho = I.CodCarrinho
LEFT JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = C.CodPessoaCliente
LEFT JOIN TBT_PRODUTO P ON P.CodProduto = I.CodProduto
LEFT JOIN TBT_ITEM_TABELA_PRECO ITP ON ITP.CodTabelaPreco = I.CodTabelaPreco AND ITP.CodProduto = I.CodProduto
WHERE I.CodCarrinho = @CodCarrinho AND I.CodItemCarrinho = @CodItemCarrinho
LIMIT 1;
