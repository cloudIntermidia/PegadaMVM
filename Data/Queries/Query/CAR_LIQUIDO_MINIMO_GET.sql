-- Conta igual a do PegadaMV, inclusive a quantidade fora do SUM: muda-la bloquearia pedidos que hoje passam.
SELECT SUM(ValorUnitarioLiquidoOriginal) * (QtdCaixa * QtdTotal) AS Minimo, SUM(ValorUnitarioLiquido) * (QtdCaixa * QtdTotal) AS Total
FROM TBT_ITEM_CARRINHO WHERE CodCarrinho = @CodCarrinho;
