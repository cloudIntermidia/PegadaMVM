DELETE FROM TBT_ITEM_ATENDIMENTO
WHERE CodAtendimento = @CodAtendimento
  AND CodProduto IN (SELECT P.CodProduto FROM TBT_PRODUTO P WHERE P.CodModelo = @CodModelo);
