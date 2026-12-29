-- PRO_TIPO_PEDIDO_PE_GET do PegadaMV: tipos de pronta entrega liberados para a pessoa, a linha e o agrupamento da linha.
SELECT TP.CodTipoPedido, TP.Descricao, IFNULL(TP.IndValidaPrazo, 0) AS ValidaPrazo
FROM TBT_TIPO_PEDIDO TP
WHERE TP.TipoPedido = 'PE'
  AND EXISTS (SELECT 1 FROM TBT_PESSOA_TIPO_PEDIDO PTP WHERE PTP.CodTipoPedido = TP.CodTipoPedido AND PTP.CodPessoa = @CodPessoa)
  AND EXISTS (SELECT 1 FROM TBT_LINHA_TIPO_PEDIDO LTP WHERE LTP.CodTipoPedido = TP.CodTipoPedido AND LTP.CodMarca = '1' AND LTP.CodLinha = @CodLinha)
  AND EXISTS (
	SELECT 1
	FROM TBT_GRUPO_LINHA_TIPO_PEDIDO GLTP
	INNER JOIN TBT_LINHA L ON L.CodAgrupamentoLinha = GLTP.CodAgrupamentoLinha AND L.CodMarca = '1' AND L.CodLinha = @CodLinha
	WHERE GLTP.CodTipoPedido = TP.CodTipoPedido
  );
