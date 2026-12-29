-- Parametro 6 do tipo de pedido: a grade precisa fechar um corrugado do modelo.
SELECT COUNT(*) FROM TBT_PARAMETRO_TIPO_PEDIDO WHERE CodTipoPedido = @CodTipoPedido AND CodParametro = '6' AND Valor = 'S';
