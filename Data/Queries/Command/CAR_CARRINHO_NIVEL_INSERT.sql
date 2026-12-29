INSERT OR IGNORE INTO TBT_CARRINHO_NIVEL (CodCarrinho, CodNivel, CodAtributo)
SELECT @CodCarrinho, CodNivel, CodAtributo
FROM TBT_NIVEL_PRODUTO
WHERE CodProduto = @CodProduto AND CodNivel IN (SELECT CodNivel FROM TBT_NIVEL WHERE QuebraPedido = '1');
