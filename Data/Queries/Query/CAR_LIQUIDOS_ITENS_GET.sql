SELECT I.ValorUnitarioLiquidoOriginal AS Minimo, I.ValorUnitarioLiquido AS Total
FROM TBT_ITEM_CARRINHO I
INNER JOIN TBT_PRODUTO P ON P.CodProduto = I.CodProduto
INNER JOIN TBT_MARCA M ON M.CodMarca = P.CodMarca
WHERE I.CodCarrinho = @CodCarrinho AND I.CodItemCarrinho NOT LIKE '%.%'
ORDER BY I.CodItemCarrinho;
