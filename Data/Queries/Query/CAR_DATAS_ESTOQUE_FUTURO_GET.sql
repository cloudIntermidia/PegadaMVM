SELECT MAX(DataDisponibilidade) FROM TBT_ITEM_CARRINHO
WHERE CodCarrinho = @CodCarrinho AND DataDisponibilidade IS NOT NULL AND DataDisponibilidade <> 'DISPONIVEL';
