-- PRO_FABRICA_POR_CARRINHO_GET do PegadaMV.
SELECT DISTINCT
 L.CodLinha,
 F.CodFabrica,
 F.Descricao
 FROM TBT_ITEM_CARRINHO IC
 INNER JOIN TBT_CARRINHO C ON IC.CodCarrinho = C.CodCarrinho
 INNER JOIN TBT_PRODUTO P ON IC.CodProduto = P.CodProduto
 INNER JOIN TBT_MODELO M ON M.CodModelo = P.CodModelo
 JOIN TBT_LINHA L ON M.CodLinha = L.CodLinha
 INNER JOIN TBT_FABRICA F ON L.CodFabrica = F.CodFabrica
 WHERE IC.CodCarrinho = @CodCarrinho;
