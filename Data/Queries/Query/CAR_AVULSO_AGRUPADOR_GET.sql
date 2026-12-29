-- "derivacao|pares|..." da caixa de onde o item avulso sai.
SELECT IPE.Agrupador
FROM TBT_ITEM_CARRINHO I
INNER JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodItemProntaEntrega = I.CodItemProntaEntrega
WHERE I.CodCarrinho = @CodCarrinho AND I.CodItemCarrinho = @CodItemCarrinho
LIMIT 1;
