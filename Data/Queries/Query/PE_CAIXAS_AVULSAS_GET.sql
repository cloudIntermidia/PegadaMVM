-- Caixas avulsas do produto no CD, mesmo com venda parcial em carrinho (BuscarCaixasEstoqueAvulso do PegadaMV).
SELECT IPE.CodItemProntaEntrega, IPE.CodGrade, IPE.Agrupador, IPE.Localizacao
FROM TBT_ITEM_PRONTA_ENTREGA IPE
WHERE IPE.CodProduto = @CodProduto AND IPE.CodFabrica = @CodFabrica AND IPE.IndEstoqueAvulso > 0 AND IPE.Quantidade > 0
ORDER BY IPE.IDExterno;
