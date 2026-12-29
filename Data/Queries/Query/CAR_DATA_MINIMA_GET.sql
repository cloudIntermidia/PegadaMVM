-- PRO_DATA_MINIMA_POR_LINHA_GET do PegadaMV.
SELECT
    MAX(LTP.DataMinima) AS DataMinima
 FROM TBT_ITEM_CARRINHO IC
 INNER JOIN TBT_CARRINHO C ON IC.CodCarrinho = C.CodCarrinho
 INNER JOIN TBT_PRODUTO P ON IC.CodProduto = P.CodProduto
 INNER JOIN TBT_MODELO M ON M.CodModelo = P.CodModelo
 INNER JOIN TBT_LINHA_TIPO_PEDIDO LTP ON M.CodLinha = LTP.CodLinha
 AND C.CodTipoPedido = LTP.CodTipoPedido
 WHERE IC.CodCarrinho = @CodCarrinho;
