SELECT COUNT(*)
FROM TBT_ITEM_TABELA_PRECO
WHERE CodTabelaPreco = @CodTabelaPreco
  AND CodProduto = @CodProduto
  AND DATE(DataPrecoFim) < DATE('now', 'localtime');
