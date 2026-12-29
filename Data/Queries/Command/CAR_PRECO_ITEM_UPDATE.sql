-- Markup nulo (produto sem PVL) mantem o que esta gravado.
UPDATE TBT_ITEM_CARRINHO
SET Markup = IFNULL(@Markup, Markup), ValorUnitarioLiquido = @Valor, IndPrecoEditado = 1
WHERE CodCarrinho = @CodCarrinho AND CodItemCarrinho = @CodItemCarrinho;
