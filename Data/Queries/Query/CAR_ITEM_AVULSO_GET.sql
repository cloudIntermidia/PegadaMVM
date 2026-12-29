SELECT COUNT(*)
FROM TBT_ITEM_CARRINHO I
INNER JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodItemProntaEntrega = I.CodItemProntaEntrega
WHERE I.CodCarrinho = @CodCarrinho AND I.CodItemCarrinho = @CodItemCarrinho AND IFNULL(IPE.IndEstoqueAvulso, 0) > 0;
